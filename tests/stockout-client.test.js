const fs = require('node:fs');
const vm = require('node:vm');
const assert = require('node:assert/strict');
const path = require('node:path');
const markup = fs.readFileSync(path.join(__dirname, '../TileMenu/StockOut.aspx'), 'utf8');
const source = markup.match(/<script type="text\/javascript">([\s\S]*?)<\/script>/)[1]
    .replace(/<%=\s*(\w+)\.ClientID\s*%>/g, '$1').replace(/<%=Label\d+\.Text%>/g, 'Required field');
const ids = [...source.matchAll(/\['(\w+)',/g)].map(match => match[1]);
let elements;
function setup() {
    elements = Object.fromEntries(ids.map(id => [id, {
        value: id === 'TxtEmail' ? 'user@example.com' : '1',
        tagName: id.startsWith('ddl') || id === 'txtresven' ? 'SELECT' : 'INPUT',
        selectedIndex: 0, options: [{ text: 'Selected' }],
        setAttribute() {}, focus() {}
    }]));
    delete elements.txtresven;
    delete elements.txtlocation;
    delete elements.ddlissuedhw;
    const attrs = {};
    return { getAttribute: key => attrs[key], setAttribute: (key, value) => attrs[key] = value };
}
const context = vm.createContext({ document: { getElementById: id => elements[id] }, alert() {} });
vm.runInContext(source, context);
let button = setup();
assert.equal(context.validateStockOut(button), true);
assert.equal(context.validateStockOut(button), false, 'double click rejected');
for (const id of ids.filter(id => !['txtresven', 'txtlocation', 'ddlissuedhw'].includes(id))) {
    button = setup();
    elements[id].value = '  ';
    assert.equal(context.validateStockOut(button), false, `${id} blank`);
    elements[id].value = id === 'TxtEmail' ? 'user@example.com' : '1';
    assert.equal(context.validateStockOut(button), true, 'validation failure permits corrected retry');
}
for (const id of ['ddlproduct', 'ddlsrno', 'ddlassetcode', 'ddlemployee', 'ddlissuetype']) {
    button = setup(); elements[id].value = '-1';
    assert.equal(context.validateStockOut(button), false, `${id} placeholder`);
}
button = setup(); elements.TxtEmail.value = 'invalid@';
assert.equal(context.validateStockOut(button), false, 'invalid email');
button = setup(); elements.ddlsrno.options[0].text = ' ';
assert.equal(context.validateStockOut(button), false, 'blank option text');
for (const id of ['txtresven', 'txtlocation', 'ddlissuedhw']) {
    button = setup();
    elements[id] = { value: '', tagName: 'INPUT', setAttribute() {}, focus() {} };
    assert.equal(context.validateStockOut(button), false, `${id} required when rendered`);
}
assert.match(markup, /OnClientClick="return validateStockOut\(this\);"/);
console.log('Client validation and double-submit checks passed.');
