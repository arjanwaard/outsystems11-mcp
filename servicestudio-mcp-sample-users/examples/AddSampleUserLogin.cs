// Add a generic "log in with a sample user" section to a Reactive Web module's native Login screen
// Context: full eSpace => { ... } lambda for applyModelApiCode (no eSpace.Save). Needs an edit session
// (servicestudio-mcp-oml SKILL.md § 2.1), at least one module role, and the template Login screen
// (LayoutBlank > Content > login-screen container > LoginForm). Builds:
//   - structure SampleUser, folder SampleUsers
//   - GetModuleRoles   GENERATED from eSpace.Roles: re-run the GENERATED parts when roles change
//   - GetSampleUsers   generic: per role, an unused holder of the role, else a random unused active user;
//                      users holding EVERY module role (superusers) are skipped (GENERATED condition term)
//   - Login_SampleUser grant the role if missing (GENERATED Switch, one Grant<Role>Role per role), then System Login
//   - Login screen: GetSampleUsers data action, LoginWithSampleUser screen action, buttons inside LoginForm
// Assembled from pieces each verified live on 11.55.99 (2026-12-16, module SampleUserLoginDemo, dev1):
// every part below was applied, merged, published and clicked through in a browser.
// Set HomeScreenName to the screen to land on after a sample login.

using OutSystems.Model;
using OutSystems.Model.Data;

eSpace => {
    const string HomeScreenName = "Home";     // flow-agnostic lookup below
    var sys = eSpace.References.Named("(System)");
    var userEnt = sys.Entities.OfType<IServerEntitySignature>().Named("User");
    // System Role is only a stub here (attributes: Id; SQL calls it "unknown entity"), but its
    // IdentifierType works as a data type and matches CheckRole / Roles.<Name>.
    var roleEnt = sys.Entities.OfType<IServerEntitySignature>().Named("Role");
    var listAppend = sys.ServerActions.Named("ListAppend");
    var listFilter = sys.ServerActions.Named("ListFilter");
    var roles = eSpace.Roles.ToList();
    if (roles.Count == 0) throw new Exception("PROBE:module has no roles - create roles first");
    // GENERATED: skip users who hold EVERY module role. That is in practice the superuser
    // (Administrator got all new roles without a grant). ListAll is an action, not a function,
    // so it can't be used inside a ListFilter condition: build the AND of CheckRole calls instead.
    var notAll = roles.Count < 2 ? "" : " and not (" + string.Join(" and ", roles.Select(r => "CheckRole(Roles." + r.Name + ", User.Id)")) + ")";

    var folder = eSpace.CreateFolder(OutSystems.Model.Enumerations.ESpaceTreeFolder.ServerActions, "SampleUsers");
    var st = eSpace.CreateStructure("SampleUser");
    st.CreateAttribute("RoleId").DataType = roleEnt.IdentifierType;
    st.CreateAttribute("RoleName").DataType = eSpace.TextType;
    st.CreateAttribute("UserId").DataType = userEnt.IdentifierType;
    st.CreateAttribute("UserName").DataType = eSpace.TextType;
    st.CreateAttribute("HasRole").DataType = eSpace.BooleanType;
    var listType = eSpace.GetOrCreateListType(st);

    // ---------- GetModuleRoles (GENERATED) ----------
    // Output must not be called "Roles": it collides with the Roles.<Name> namespace and is renamed Roles2.
    // O11 expressions have no record literals, so each role is an Assign into a local + ListAppend.
    var gmr = eSpace.CreateServerAction("GetModuleRoles");
    gmr.Folder = folder;
    gmr.Description = "Generated: one entry per role of this module. Regenerate when roles change.";
    gmr.CreateOutputParameter("ModuleRoles").DataType = listType;
    gmr.CreateLocalVariable("Item").DataType = st;
    var g0 = gmr.CreateNode<OutSystems.Model.Logic.Nodes.IStartNode>();
    g0.HorizontalPosition = 400; g0.VerticalPosition = 300;
    OutSystems.Model.Logic.Nodes.IActionNode prev = g0;
    foreach (var r in roles) {
        var a = gmr.CreateNode<OutSystems.Model.Logic.Nodes.IAssignNode>(r.Name).ConnectedBelow(prev);
        a.CreateAssignment("Item.RoleId", "Roles." + r.Name);
        a.CreateAssignment("Item.RoleName", "\"" + r.Name + "\"");
        var add = gmr.CreateNode<OutSystems.Model.Logic.Nodes.IExecuteServerActionNode>("Add" + r.Name).ConnectedBelow(a);
        add.Action = listAppend;
        add.SetArgumentValue(listAppend.InputParameters.Named("List"), "ModuleRoles");
        add.SetArgumentValue(listAppend.InputParameters.Named("Element"), "Item");
        prev = add;
    }
    gmr.CreateNode<OutSystems.Model.Logic.Nodes.IEndNode>().ConnectedBelow(prev);

    // ---------- GetSampleUsers (generic) ----------
    var gsu = eSpace.CreateServerAction("GetSampleUsers");
    gsu.Folder = folder;
    gsu.Description = "Per module role: an unused user who already holds it, else a random unused active user (granted on login). Users holding every module role (superusers) are skipped.";
    gsu.CreateOutputParameter("SampleUsers").DataType = listType;
    gsu.CreateLocalVariable("Current").DataType = st;
    var used = gsu.CreateLocalVariable("UsedIds");
    used.DataType = eSpace.TextType;
    used.SetDefaultValue("\",\"");
    var s0 = gsu.CreateNode<OutSystems.Model.Logic.Nodes.IStartNode>();
    s0.HorizontalPosition = 400; s0.VerticalPosition = 300;
    var callRoles = gsu.CreateNode<OutSystems.Model.Logic.Nodes.IExecuteServerActionNode>("GetModuleRoles").ConnectedBelow(s0);
    callRoles.Action = gmr;
    var q = gsu.CreateNode<OutSystems.Model.Logic.Nodes.ISQLNode>("GetUsers").ConnectedBelow(callRoles);
    q.CreateOutput(userEnt);
    q.SetMaxRecords("200");
    q.Statement = "SELECT {User}.* FROM {User} WHERE {User}.[Is_Active] = 1 ORDER BY NEWID()"; // SQL Server; Oracle: ORDER BY DBMS_RANDOM.VALUE
    var fe = gsu.CreateNode<OutSystems.Model.Logic.Nodes.IForEachNode>().ConnectedBelow(q);
    fe.SetRecordList("GetModuleRoles.ModuleRoles");
    int x0 = fe.HorizontalPosition + 2600, y0 = fe.VerticalPosition;
    var holders = gsu.CreateNode<OutSystems.Model.Logic.Nodes.IExecuteServerActionNode>("Holders");
    holders.HorizontalPosition = x0; holders.VerticalPosition = y0;
    holders.Action = listFilter;
    holders.SetArgumentValue(listFilter.InputParameters.Named("SourceList"), "GetUsers.List");
    holders.SetArgumentValue(listFilter.InputParameters.Named("Condition"),
        "CheckRole(GetModuleRoles.ModuleRoles.Current.RoleId, User.Id) and Index(UsedIds, \",\" + User.Id + \",\") = -1" + notAll);
    fe.CycleTarget = holders;
    var ifHolder = gsu.CreateNode<OutSystems.Model.Logic.Nodes.IIfNode>();
    ifHolder.HorizontalPosition = x0; ifHolder.VerticalPosition = y0 + 1400;
    ifHolder.SetCondition("not Holders.FilteredList.Empty");
    holders.Target = ifHolder;
    var pickHolder = gsu.CreateNode<OutSystems.Model.Logic.Nodes.IAssignNode>("PickHolder");
    pickHolder.HorizontalPosition = x0; pickHolder.VerticalPosition = y0 + 4200;
    pickHolder.CreateAssignment("Current", "GetModuleRoles.ModuleRoles.Current");
    pickHolder.CreateAssignment("Current.UserId", "Holders.FilteredList[0].User.Id");
    pickHolder.CreateAssignment("Current.UserName", "Holders.FilteredList[0].User.Name");
    pickHolder.CreateAssignment("Current.HasRole", "True");
    ifHolder.TrueTarget = pickHolder;
    var unused = gsu.CreateNode<OutSystems.Model.Logic.Nodes.IExecuteServerActionNode>("Unused");
    unused.HorizontalPosition = x0 + 2600; unused.VerticalPosition = y0 + 1400;
    unused.Action = listFilter;
    unused.SetArgumentValue(listFilter.InputParameters.Named("SourceList"), "GetUsers.List");
    unused.SetArgumentValue(listFilter.InputParameters.Named("Condition"), "Index(UsedIds, \",\" + User.Id + \",\") = -1" + notAll);
    ifHolder.FalseTarget = unused;
    var ifRandom = gsu.CreateNode<OutSystems.Model.Logic.Nodes.IIfNode>();
    ifRandom.HorizontalPosition = x0 + 2600; ifRandom.VerticalPosition = y0 + 2800;
    ifRandom.SetCondition("not Unused.FilteredList.Empty");
    unused.Target = ifRandom;
    ifRandom.FalseTarget = fe;                       // no user left: skip this role
    var pickRandom = gsu.CreateNode<OutSystems.Model.Logic.Nodes.IAssignNode>("PickRandom");
    pickRandom.HorizontalPosition = x0 + 2600; pickRandom.VerticalPosition = y0 + 4200;
    pickRandom.CreateAssignment("Current", "GetModuleRoles.ModuleRoles.Current");
    pickRandom.CreateAssignment("Current.UserId", "Unused.FilteredList[0].User.Id");
    pickRandom.CreateAssignment("Current.UserName", "Unused.FilteredList[0].User.Name");
    pickRandom.CreateAssignment("Current.HasRole", "False");
    ifRandom.TrueTarget = pickRandom;
    var addSu = gsu.CreateNode<OutSystems.Model.Logic.Nodes.IExecuteServerActionNode>("AddSampleUser");
    addSu.HorizontalPosition = x0; addSu.VerticalPosition = y0 + 5600;
    addSu.Action = listAppend;
    addSu.SetArgumentValue(listAppend.InputParameters.Named("List"), "SampleUsers");
    addSu.SetArgumentValue(listAppend.InputParameters.Named("Element"), "Current");
    pickHolder.Target = addSu;
    pickRandom.Target = addSu;
    var mark = gsu.CreateNode<OutSystems.Model.Logic.Nodes.IAssignNode>("MarkUsed");
    mark.HorizontalPosition = x0; mark.VerticalPosition = y0 + 7000;
    mark.CreateAssignment("UsedIds", "UsedIds + Current.UserId + \",\"");
    addSu.Target = mark;
    mark.Target = fe;
    var e1 = gsu.CreateNode<OutSystems.Model.Logic.Nodes.IEndNode>();
    e1.HorizontalPosition = fe.HorizontalPosition; e1.VerticalPosition = y0 + 8600;
    fe.Target = e1;

    // ---------- Login_SampleUser (Switch GENERATED) ----------
    var ls = eSpace.CreateServerAction("Login_SampleUser");
    ls.Folder = folder;
    ls.Description = "Grants the role if the user lacks it, then logs the user in without a password. Demo only.";
    ls.CreateInputParameter("UserId").DataType = userEnt.IdentifierType;
    ls.CreateInputParameter("RoleId").DataType = roleEnt.IdentifierType;
    var l0 = ls.CreateNode<OutSystems.Model.Logic.Nodes.IStartNode>();
    l0.HorizontalPosition = 400; l0.VerticalPosition = 300;
    var ifHas = ls.CreateNode<OutSystems.Model.Logic.Nodes.IIfNode>().ConnectedBelow(l0);
    ifHas.SetCondition("CheckRole(RoleId, UserId)");
    var login = ls.CreateNode<OutSystems.Model.Logic.Nodes.IExecuteServerActionNode>("Login");
    login.Action = sys.ServerActions.Named("Login");
    login.SetArgumentValue(login.Action.InputParameters.Named("UserId"), "UserId");
    login.SetArgumentValue(login.Action.InputParameters.Named("Persistent"), "False");
    var sw = ls.CreateNode<OutSystems.Model.Logic.Nodes.ISwitchNode>();
    sw.HorizontalPosition = ifHas.HorizontalPosition + 2600; sw.VerticalPosition = ifHas.VerticalPosition;
    ifHas.FalseTarget = sw;
    int col = 0;
    foreach (var r in roles) {
        var c = sw.CreateCondition();
        c.SetValue("RoleId = Roles." + r.Name);
        var g = ls.CreateNode<OutSystems.Model.Logic.Nodes.IExecuteServerActionNode>(r.GrantRoleAction.Name);
        g.Action = r.GrantRoleAction;                       // Grant<Role>Role(UserId)
        g.SetArgumentValue(r.GrantRoleAction.InputParameters.Named("UserId"), "UserId");
        g.HorizontalPosition = sw.HorizontalPosition + col * 2600; g.VerticalPosition = sw.VerticalPosition + 1600;
        c.Target = g;
        g.Target = login;
        col++;
    }
    sw.OtherwiseTarget = login;
    ifHas.TrueTarget = login;
    login.HorizontalPosition = ifHas.HorizontalPosition; login.VerticalPosition = sw.VerticalPosition + 3200;
    ls.CreateNode<OutSystems.Model.Logic.Nodes.IEndNode>().ConnectedBelow(login);

    // ---------- Login screen ----------
    var loginScr = eSpace.MobileFlows.Named("Common").Nodes.OfType<OutSystems.Model.UI.Mobile.IMobileScreen>().Named("Login");
    var home = eSpace.MobileFlows.SelectMany(f => f.Nodes).OfType<OutSystems.Model.UI.Mobile.IMobileScreen>().Named(HomeScreenName);

    var da = loginScr.CreateDataAction("GetSampleUsers");
    da.OutputParameters.ToList().ForEach(p => p.Delete());
    da.CreateOutputParameter("SampleUsers").DataType = listType;
    var d0 = da.CreateNode<OutSystems.Model.Logic.Nodes.IStartNode>();
    d0.HorizontalPosition = 400; d0.VerticalPosition = 300;
    var dcall = da.CreateNode<OutSystems.Model.Logic.Nodes.IExecuteServerActionNode>("GetSampleUsers").ConnectedBelow(d0);
    dcall.Action = gsu;
    var dassign = da.CreateNode<OutSystems.Model.Logic.Nodes.IAssignNode>().ConnectedBelow(dcall);
    dassign.CreateAssignment("SampleUsers", "GetSampleUsers.SampleUsers");
    da.CreateNode<OutSystems.Model.Logic.Nodes.IEndNode>().ConnectedBelow(dassign);

    var act = loginScr.CreateScreenAction("LoginWithSampleUser");
    act.CreateInputParameter("UserId").DataType = userEnt.IdentifierType;
    act.CreateInputParameter("RoleId").DataType = roleEnt.IdentifierType;
    var a0 = act.CreateNode<OutSystems.Model.Logic.Nodes.IStartNode>();
    a0.HorizontalPosition = 400; a0.VerticalPosition = 300;
    var ex = act.CreateNode<OutSystems.Model.Logic.Nodes.IExecuteServerActionNode>("Login_SampleUser").ConnectedBelow(a0);
    ex.Action = ls;
    ex.SetArgumentValue(ls.InputParameters.Named("UserId"), "UserId");
    ex.SetArgumentValue(ls.InputParameters.Named("RoleId"), "RoleId");
    var dest = act.CreateNode<OutSystems.Model.Logic.Nodes.IDestinationNode>().ConnectedBelow(ex);
    dest.Destination = home;

    // Put the section INSIDE LoginForm (the white card). Its parent, the "login-screen" container, is a
    // flex row: a sibling of the form renders beside the card, not below it.
    var layout = loginScr.Widgets.OfType<OutSystems.Model.UI.Mobile.Widgets.IMobileBlockInstanceWidget>().First();
    var host = layout.PlaceholdersContent.First(p => p.Placeholder?.Name == "Content")
                     .Widgets.OfType<ServiceStudio.Plugin.NRWidgets.IContainer>().First();
    var form = host.Widgets.OfType<ServiceStudio.Plugin.NRWidgets.IForm>().First();
    var sec = form.CreateWidget<ServiceStudio.Plugin.NRWidgets.IContainer>();   // appended after the Login button
    sec.Name = "SampleUsers";
    sec.SetStyle("\"margin-top-l\"");
    var div = sec.CreateWidget<ServiceStudio.Plugin.NRWidgets.IContainer>();
    div.Name = "SampleUsersDivider";
    div.CustomStyle = "display:flex; align-items:center; gap:12px; color:var(--color-neutral-7); font-size:var(--font-size-xs); margin-bottom:var(--space-base);";
    div.CreateWidget<ServiceStudio.Plugin.NRWidgets.IContainer>().CustomStyle = "flex:1; height:1px; background:var(--color-neutral-4);";
    div.CreateWidget<OutSystems.Model.UI.Mobile.Widgets.ITextWidget>().Text = "or log in with a sample user";
    div.CreateWidget<ServiceStudio.Plugin.NRWidgets.IContainer>().CustomStyle = "flex:1; height:1px; background:var(--color-neutral-4);";
    var lst = sec.CreateWidget<ServiceStudio.Plugin.NRWidgets.IList>();
    lst.Name = "SampleUserList";
    lst.SetSource("GetSampleUsers.SampleUsers");
    var row = lst.CreateWidget<ServiceStudio.Plugin.NRWidgets.IContainer>();
    row.CustomStyle = "margin-bottom:var(--space-s);";
    var btn = row.CreateWidget<ServiceStudio.Plugin.NRWidgets.IButton>();
    btn.Name = "SampleUserButton";
    btn.SetStyle("\"btn full-width\"");                 // IButton.Style is read-only: use SetStyle
    btn.CustomStyle = "display:flex; justify-content:space-between; align-items:center;";
    btn.Widgets.ToList().ForEach(w => w.Delete());       // drop the default "Button" text
    btn.CreateWidget<ServiceStudio.Plugin.NRWidgets.IExpression>().SetValue("GetSampleUsers.SampleUsers.Current.UserName");
    var tag = btn.CreateWidget<ServiceStudio.Plugin.NRWidgets.IContainer>();
    tag.CustomStyle = "font-size:var(--font-size-xs); padding:2px 8px; border-radius:var(--border-radius-rounded); background:var(--color-neutral-2); color:var(--color-neutral-8);";
    tag.CreateWidget<ServiceStudio.Plugin.NRWidgets.IExpression>().SetValue("GetSampleUsers.SampleUsers.Current.RoleName");
    btn.OnClick.Destination = act;
    btn.OnClick.SetArgumentValue(act.InputParameters.Named("UserId"), "GetSampleUsers.SampleUsers.Current.UserId");
    btn.OnClick.SetArgumentValue(act.InputParameters.Named("RoleId"), "GetSampleUsers.SampleUsers.Current.RoleId");
}
