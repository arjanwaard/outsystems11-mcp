---
name: servicestudio-mcp-sample-users
description: >-
  Adds a "log in with a sample user" section to an O11 Reactive Web module's
  native Login screen via the Service Studio MCP `applyModelApiCode` tool: one
  button per module role, labelled with a real user's name and a role tag.
  Users are picked at runtime, not hard-coded: for each role, an active user
  who already holds it (and isn't shown for another role, nor a superuser), otherwise a random
  unused active user. On click, the role is granted if the user lacks it, then
  the user is logged in with System `Login(UserId)`, so no passwords or seeded
  accounts are needed. Ships one liftable lambda that builds the whole thing
  and the traps hit building it (System `Role` is only a stub, so the role list
  and the grant Switch are generated from `eSpace.Roles`; an output named
  `Roles` collides with `Roles.<Name>`; no record literals; the section must go
  inside `LoginForm`). Use when the user asks to "add sample-user login",
  "quick login per role", "log in as each role without a password", "add
  test users to the login screen", or similar, in an O11 module open in
  Service Studio. O11 counterpart of the ODC skill
  `outsystems-sample-user-login` (Mentor, fixed user pool with a shared
  password), which does not apply here. Companion to `servicestudio-mcp-oml`:
  load that skill first for the lambda contract, tool envelope and edit session.
license: MIT
compatibility: Requires the `servicestudio` MCP server connected to a running Service Studio with an O11 Reactive Web module open, and the `servicestudio-mcp-oml` skill (same `applyModelApiCode` contract, `eSpaceName`/`sessionToken` conventions and edit session; not restated here). The random pick uses SQL Server syntax.
metadata:
  author: arjanwaard
  origin: distilled from a live session on Service Studio 11.55.99, MCP contract 3 (2026-12-16), building module SampleUserLoginDemo (roles Viewer, Editor, Approver) on a dev environment. Every part of examples/AddSampleUserLogin.cs was applied, merged, published and tested in a browser (grant on first login, holder kept on reload, role-gated screens allow and deny). The lambda assembles those verified parts; it was not re-run as one piece.
---

# Sample-user quick login for an O11 Reactive module

Companion to **`servicestudio-mcp-oml`**: read it first for the full-lambda
contract (`eSpace => { ... }`, no `eSpace.Save`), the `input` + `sessionToken`
envelope, the edit session (`startOmlEditSession` → apply → `omlMerge` →
`endOmlEditSession`) and the Beta notice for write tools.

## What it builds

| Element | Kind | Generic? |
|---|---|---|
| `SampleUser` structure (`RoleId`, `RoleName`, `UserId`, `UserName`, `HasRole`) | structure | yes |
| `SampleUsers` server-action folder | folder | yes |
| `GetModuleRoles` → `ModuleRoles` (one entry per role) | server action | **generated** from `eSpace.Roles` |
| `GetSampleUsers` → `SampleUsers` | server action | yes, except the superuser term (**generated**) |
| `Login_SampleUser(UserId, RoleId)`: grant if missing, then `Login` | server action | Switch **generated**, one `Grant<Role>Role` per role |
| Login screen: `GetSampleUsers` data action, `LoginWithSampleUser` screen action, section in `LoginForm` | UI | yes |

**Picking users (`GetSampleUsers`)**, per role in `ModuleRoles`:
1. `GetUsers` (SQL): active users in random order (`ORDER BY NEWID()`, max 200).
2. `Holders` = users with `CheckRole(role, User.Id)` not yet shown for another role → take the first.
3. Otherwise `Unused` = any user not yet shown → take the first (random). It gets the role on login.
4. No user left → the role is skipped.
5. **Superusers are skipped:** a user who holds *every* module role is left out of both filters.
   On a live environment Administrator held all three brand-new roles without any grant (superuser
   behaviour), so it would otherwise show up as a "sample" user with full access. The term is
   generated (`and not (CheckRole(Roles.A, User.Id) and CheckRole(Roles.B, User.Id) …)`) because
   `ListAll` is an action, not a function, and can't be used in a condition. Only applied with 2+ roles.
6. Shown user ids go in a `UsedIds` text (`",12,34,"`), so every role gets a different user. Without
   this, an admin holding every role is shown on every button and the grant path never runs
   (happened on the first live run).

The result is random the first time and stable afterwards: once granted, a user is
an existing holder and is picked again on every visit.

## Procedure

1. **Check the module.** `listOpenModules` → `moduleType: "Reactive"`. The module needs **at least
   one role**, and the template Login screen: `Common/Login` → `LayoutBlank` → `Content` → a
   `login-screen` container → `IForm` `LoginForm`. Probe the tree if it was customised (see
   [`examples/AddSampleUserLogin.cs`](examples/AddSampleUserLogin.cs) for the lookup path).
   Pick the landing screen after login (`HomeScreenName` in the lambda). The template has no
   default screen and the Model API can't set one, so create a screen if needed.
2. **Tell the user before building:**
   - Anyone who can open the Login page can log in as the listed users **without a password**,
     in every environment the module is published to. There is no environment gate. Add one
     (for example a site property checked in `GetSampleUsers` and `Login_SampleUser`) if it
     could reach production.
   - A grant is **permanent**: a randomly picked user keeps the role after the demo.
   - It writes the module (Beta write tools).
3. **Apply** [`examples/AddSampleUserLogin.cs`](examples/AddSampleUserLogin.cs) in an edit
   session (`imports: ["OutSystems.Model.Data"]`). Expected validation result: no errors, two
   warnings: "Security Warning" (an anonymous screen calls a server action) and "Unexpected Login"
   (System `Login` instead of the Users module's actions). Both are inherent to the pattern.
4. **Merge, end the session, publish** only if the user asked for it (`servicestudio-mcp-oml` § 3.1–3.2).
5. **Test in the browser**, if the module was published and your agent has a browser tool; otherwise
   report the login as not verified live. `searchApps` returns the host name as `environment` (if it
   doesn't, see "Finding the host to test against" in `servicestudio-mcp-oml`,
   `reference/reactive-ui-creation.md` § 7). Open `https://<host>/<Module>/Login`, check one
   button per role with three different names, click one, then confirm the user has the role
   (role-gated screen opens; another role's screen redirects to `InvalidPermissions`). Reload the
   Login page: users who now hold their role stay on their button.

## When roles change

Re-generate the three generated parts; the rest stays:
- `GetModuleRoles`: delete its nodes, re-create one Assign + `ListAppend` per role (the loop in the example).
- `GetSampleUsers`: the superuser term in the `Holders` and `Unused` conditions.
- `Login_SampleUser`: one Switch condition `RoleId = Roles.<Name>` → `Grant<Role>Role(UserId)` per role.

## Traps (each hit live)

- **System `Role` is a stub.** Through `(System)` it exposes only `Id`, and a SQL query on `{Role}`
  fails with `InvalidSQL_UnknownEntity`. So the roles can't be read at runtime, and `User_Role`
  isn't referenced either, which rules out a generic grant by id. That's why the role list and the grant
  are generated. `roleEnt.IdentifierType` still works as a data type and matches `Roles.<Name>`
  and `CheckRole(RoleId, UserId)`. Adding the dependency isn't possible over MCP.
- **No generic grant action.** Only per-role `role.GrantRoleAction` (`Grant<Role>Role(UserId)`).
  The Users module exposes login/logout only.
- **Output named `Roles` is silently renamed `Roles2`**, because it collides with the `Roles.<Name>`
  namespace. Every expression referring to it then fails. Use `ModuleRoles`.
- **No record literals in O11 expressions.** `SampleUser{ RoleId: … }` fails with "unexpected '{'".
  Assign into a local, then `ListAppend` it.
- **`ListFilter` condition scope:** over an entity list, name the entity (`User.Id`). Over a
  structure list, use the source's `.Current` (`GetModuleRoles.ModuleRoles.Current.RoleId`);
  `SampleUser.RoleId` fails with "Can't identify 'SampleUser'".
- **Section placement:** a sibling of `LoginForm` renders *beside* the card, because the `login-screen`
  container is a flex row. Create it inside the form. Widgets can't be moved across parents, so
  fixing it later means delete and recreate.
- **`IButton.Style` is read-only** (CS0200): use `btn.SetStyle("\"btn full-width\"")`. A fresh
  button ships a default text child; delete it before adding your own content.
- **`CreateFolder` takes the tree section first:** `CreateFolder(ESpaceTreeFolder.ServerActions, "SampleUsers")`.
- **`IStartNode` / `IEndNode` are ambiguous** once `OutSystems.Model.Logic.Nodes` is imported
  (BusinessProcesses has the same names): write them fully qualified.
- **`endOmlEditSession` returned `discardedChanges: true`** right after a merge that reported all
  changes merged. The live module had everything (checked with `runQuery`), so check the live module
  rather than trusting that flag.
- **Database:** `ORDER BY NEWID()` is SQL Server. On Oracle use `ORDER BY DBMS_RANDOM.VALUE`.

## Compared with the ODC skill

`outsystems-sample-user-login` (ODC) drives Mentor, reuses a fixed pool of 8 identities with a
shared password and logs in with credentials. This skill uses the environment's real users,
grants roles on demand and logs in by user id: no passwords, nothing seeded, no Mentor.
