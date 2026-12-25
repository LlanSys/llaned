# Module rollout to workspaces

How a customer workspace receives a module, and how its administrator gains the module's permissions.

## Enabling a module

A platform operator with the manage-modules permission uses Control Panel → Tenants → Manage modules
(`POST api/v1/control-plane/tenants/{id}/modules`). A module can be enabled when:

- `IDeployedModules` contains it: `DeployedModuleManifest.Modules` lists it, so this build contains its code, and the
  deployment's configuration has not switched it off. A module added to the manifest becomes assignable without changing
  the handler.
- Its `ModuleDefinitions` row is active and not retired.
- Every module in the row's `DependencyKeys` is already available to the workspace. Core and IAM are exempt because
  workspace setup assigns them.

An expired assignment can be enabled again, like a removed one.

## Administrator permissions

Workspace setup creates the **Tenant Administrator** role with the permissions available at that moment. Because
`IamDelegation` lets people grant only what they hold, `IWorkspaceAdministratorAccess` adds the missing permissions when
a module is enabled or re-enabled, and when setup is repeated:

- Only the role named `Tenant Administrator` with template key `iam-administrator` changes. Roles copied from that
  template, other roles and other workspaces do not.
- Only catalogue permissions of modules the workspace can use now are added. `IamDelegation.CanChangeRolesAsync` refuses
  to assign a role that holds unavailable permissions.
- It only adds. Disabling a module leaves its permissions on the role, where they have no effect, so re-enabling adds
  nothing twice. While they are there, the administrator role cannot be assigned to another person or removed from one
  until the module is enabled again.

Live sessions pick up the permissions on their next request.

## Modules switched off for a whole deployment

`Payments:Enabled=false`, the default, removes Payments from `IDeployedModules`. The Control Panel shows the module as
**Not in this deployment**, it cannot be assigned, and workspaces that have it lose its menu, pages, permissions and APIs.
`PaymentsController` is removed at startup, so its routes return 404 even to callers who are not signed in.

Assignments and role permissions are kept, so turning the module on again restores them. Unlike disabling a module for
one workspace, this does not block the administrator role: `IamDelegation` ignores permissions of a switched-off module
when a role is assigned or removed, provided the person making the change also holds those permissions through their own
roles or grants. Otherwise someone could hand out access that comes into force when the module returns.

## Isolated stamps and failures

The assignment is in ControlPlane and the role is in the workspace's IAM database, so they cannot share a transaction.
ControlPlane commits first. The role is then updated immediately if this host serves the workspace's stamp. If it does
not, or the IAM write fails, the module stays enabled and the request succeeds.

`WorkspaceAdministratorAccessWorker` runs on every API host. Every five minutes it repeats the grant for the active,
initialized workspaces on its own stamp (all workspaces when `Tenant:DeploymentStampId` is unset). Therefore:

- An administrator on an isolated stamp can wait up to five minutes after an operator enables a module centrally.
- A failed grant is retried without operator action. One unreachable workspace does not block the others.
- Workspaces that were enabled before this behaviour existed, and permissions later added to an enabled module, are
  also caught up.

Concurrent grants update the role's concurrency stamp in the same transaction, so only one succeeds.

## Demo workspace

Entering the demo still enables only Core, IAM, Showcase and, when the deployment has it on, Payments. LlanEd modules have no demo fixture, so a demo
reset would leave uploaded scripts and grades behind, and intake and grading can call paid providers. An operator can
add a LlanEd module to the demo workspace explicitly; demo entry leaves that choice alone.
