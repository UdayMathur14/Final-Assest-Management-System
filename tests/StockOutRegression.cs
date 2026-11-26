using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Web.UI.WebControls;
using TileMenu;

// Compiles with the actual page code/designer. No database or email is used.
internal static class StockOutRegression
{
    private static int checks;
    private static readonly BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic;
    private static T Field<T>(StockOut page, string name) where T : class
    {
        return typeof(StockOut).GetField(name, Flags).GetValue(page) as T;
    }
    private static StockOut ValidPage()
    {
        var page = new StockOut();
        foreach (var field in typeof(StockOut).GetFields(Flags))
        {
            if (!typeof(WebControl).IsAssignableFrom(field.FieldType)) continue;
            var control = (WebControl)Activator.CreateInstance(field.FieldType);
            field.SetValue(page, control);
            var list = control as ListControl;
            if (list != null)
            {
                list.Items.Add(new ListItem("--Select--", "-1"));
                list.Items.Add(new ListItem("Selected", "1"));
                list.SelectedValue = "1";
            }
            var text = control as TextBox;
            if (text != null) text.Text = "Valid value";
        }
        Field<TextBox>(page, "txtdate").Text = "28/Oct/2026";
        Field<TextBox>(page, "txterdate").Text = "";
        Field<TextBox>(page, "TxtEmail").Text = "employee@example.com";
        Field<DropDownList>(page, "txtresven").Visible = false;
        Field<TextBox>(page, "txtlocation").Visible = false;
        Field<DropDownList>(page, "ddlissuedhw").Visible = false;
        return page;
    }
    private static List<string> Errors(StockOut page)
    {
        var args = new object[] { DateTime.MinValue, null };
        return (List<string>)typeof(StockOut).GetMethod("ValidateStockOut", Flags).Invoke(page, args);
    }
    private static void Check(bool condition, string name)
    {
        if (!condition) throw new Exception("FAILED: " + name);
        checks++;
    }
    public static void Main()
    {
        Check(Errors(ValidPage()).Count == 0, "complete form permits optional return date");
        foreach (var name in new[] { "typemaster", "ddlOAC", "ddlproduct", "ddlmake", "ddltype", "ddlmodel", "ddlsrno", "ddlassetcode", "ddlemployee", "ddlissuetype" })
        {
            var page = ValidPage();
            Field<ListControl>(page, name).SelectedValue = "-1";
            Check(Errors(page).Count > 0, name + " placeholder is rejected");
            Field<ListControl>(page, name).Items.Clear();
            Check(Errors(page).Count > 0, name + " empty options are rejected");
        }
        foreach (var name in new[] { "txtEmpName", "TxtEmail" })
        {
            var page = ValidPage();
            Field<TextBox>(page, name).Text = "   ";
            Check(Errors(page).Count > 0, name + " whitespace is rejected");
        }
        var optionalRemarks = ValidPage();
        Field<TextBox>(optionalRemarks, "txtremarks").Text = "";
        Check(Errors(optionalRemarks).Count == 0, "blank remarks are optional");
        foreach (var value in new[] { "", "31/Feb/2026", "bad date", "01/Jan/1600" })
        {
            var page = ValidPage();
            Field<TextBox>(page, "txtdate").Text = value;
            Check(Errors(page).Count > 0, "invalid issue date: " + value);
        }
        foreach (var value in new[] { "Permanent", "Temporary" })
        {
            var page = ValidPage();
            Field<DropDownList>(page, "ddlissuetype").SelectedItem.Text = value;
            Check(Errors(page).Count == 0, value + " permits blank optional date");
        }
        foreach (var value in new[] { "bad date", "27/Oct/2026" })
        {
            var page = ValidPage();
            Field<TextBox>(page, "txterdate").Text = value;
            Check(Errors(page).Count > 0, "invalid return date: " + value);
        }
        var validReturn = ValidPage();
        Field<TextBox>(validReturn, "txterdate").Text = "29/Oct/2026";
        Check(Errors(validReturn).Count == 0, "valid optional return date");
        var badEmail = ValidPage();
        Field<TextBox>(badEmail, "TxtEmail").Text = "invalid@";
        Check(Errors(badEmail).Count > 0, "invalid email");
        var mismatch = ValidPage();
        Field<DropDownList>(mismatch, "ddlassetcode").Items.Add(new ListItem("Other asset", "2"));
        Field<DropDownList>(mismatch, "ddlassetcode").SelectedValue = "2";
        Check(Errors(mismatch).Count > 0, "serial/asset mismatch");
        foreach (var name in new[] { "txtresven", "ddlissuedhw" })
        {
            var page = ValidPage();
            var control = Field<DropDownList>(page, name);
            control.Visible = true;
            control.SelectedValue = "-1";
            Check(Errors(page).Count > 0, name + " mandatory when visible");
            control.Visible = false;
            Check(Errors(page).Count == 0, name + " ignored when hidden");
        }
        var location = ValidPage();
        Field<TextBox>(location, "txtlocation").Visible = true;
        Field<TextBox>(location, "txtlocation").Text = " ";
        Check(Errors(location).Count > 0, "location mandatory when visible");
        var reset = ValidPage();
        typeof(StockOut).GetMethod("Clear", Flags).Invoke(reset, null);
        foreach (var name in new[] { "txtdate", "txtEmpName", "TxtEmail", "txtlocation", "txterdate", "txtremarks", "Hidden1" })
            Check(Field<TextBox>(reset, name).Text == "", "reset clears " + name);
        foreach (var name in new[] { "ddlproduct", "ddlmake", "ddltype", "ddlmodel", "ddlsrno", "ddlassetcode", "ddlemployee", "txtresven", "ddlissuetype", "ddlissuedhw" })
            Check(Field<DropDownList>(reset, name).SelectedValue == "-1", "reset clears " + name);
        Console.WriteLine("Server validation/reset: " + checks + " checks passed.");
    }
}
