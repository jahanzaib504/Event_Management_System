import { useState, type FormEvent } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { KeyRound, Plus, Shield, Tag, Trash2, Users, X } from 'lucide-react';
import toast from 'react-hot-toast';
import { deleteCategory, getCategories, saveCategory } from '../../../services/eventService';
import { cancelRegistration, getAllRegistrations } from '../../../services/registrationService';
import { createRole, deleteRole, getPermissions, getRoles, setRolePermissions } from '../../../services/roleService';
import { getUsers, updateUserRoles } from '../../../services/userService';
import { hasPermission, permissions } from '../../../shared/auth/permissions';
import type { Category, Permission, Registration, Role } from '../../../shared/types/EventTypes';
import type { User } from '../../../shared/types/User';
import { useUser } from '../../../shared/store/userStore';
import { getApiErrorMessage } from '../../../utils/getApiErrorMessage';
import { darkButtonStyles, emptyInlineStyles, errorNoticeStyles, eyebrowStyles, formControlStyles, iconButtonStyles, mutedStyles, noticeStyles, outlineButtonStyles, panelHeadingStyles, panelStyles, primaryButtonStyles, smallButtonStyles, textButtonStyles } from '../../../shared/styles';

const isDefaultRole = (name: string) =>
  ['admin', 'organizer', 'attendee'].includes(name.trim().toLowerCase());

function CategoryManager() {
  const granted = useUser((state) => state.permissions);
  const queryClient = useQueryClient();
  const [name, setName] = useState('');
  const [description, setDescription] = useState('');
  const [editing, setEditing] = useState<Category | null>(null);
  const canCreate = hasPermission(granted, permissions.categoriesCreate);
  const canEdit = hasPermission(granted, permissions.categoriesUpdate);
  const canDelete = hasPermission(granted, permissions.categoriesDelete);
  const { data: categories = [], isPending, isError } = useQuery({
    queryKey: ['categories'],
    queryFn: getCategories,
    enabled: hasPermission(granted, permissions.categoriesView),
  });
  const clearForm = () => { setEditing(null); setName(''); setDescription(''); };
  const refresh = () => {
    void queryClient.invalidateQueries({ queryKey: ['categories'] });
    clearForm();
  };
  const saveMutation = useMutation({
    mutationFn: () => saveCategory({ name: name.trim(), description: description.trim() || null }, editing?.id),
    onSuccess: refresh,
    onError: (error) => toast.error(getApiErrorMessage(error, 'Could not save this category.')),
  });
  const deleteMutation = useMutation({
    mutationFn: deleteCategory,
    onSuccess: refresh,
    onError: (error) => toast.error(getApiErrorMessage(error, 'Could not delete the category. It may still be in use.')),
  });
  const submit = (event: FormEvent) => { event.preventDefault(); saveMutation.mutate(); };

  if (!hasPermission(granted, [...permissions.categoriesView, ...permissions.categoriesCreate, ...permissions.categoriesUpdate, ...permissions.categoriesDelete])) return null;
  return (
    <section className={panelStyles}>
      <div className={panelHeadingStyles}><div><p className={`${eyebrowStyles} mb-[5px]`}>EVENT TAXONOMY</p><h2 className="m-0 flex items-center gap-[9px] text-[19px] font-semibold"><Tag size={20} className="text-violet" /> Categories</h2></div></div>
      {(canCreate || (editing && canEdit)) && <form className="mb-[13px] flex items-center gap-2 max-[650px]:items-stretch max-[650px]:flex-col" onSubmit={submit}>
        <input className={`${formControlStyles} max-w-[220px]`} required maxLength={100} placeholder="Category name" value={name} onChange={(e) => setName(e.target.value)} />
        <input className={formControlStyles} maxLength={255} placeholder="Short description (optional)" value={description} onChange={(e) => setDescription(e.target.value)} />
        <button className={`${darkButtonStyles} ${smallButtonStyles} shrink-0`} disabled={saveMutation.isPending}>{editing ? 'Save' : 'Add category'}</button>
        {editing && <button type="button" className={iconButtonStyles} onClick={clearForm} aria-label="Cancel edit"><X size={17} /></button>}
      </form>}
      {isPending ? <div className={mutedStyles}>Loading categories…</div> : isError ? <div className={errorNoticeStyles}>You don’t have access to view categories.</div> : (
        <div className="grid">{categories.map((category) => <div className="flex min-h-[53px] items-center justify-between gap-[14px] border-t border-[#f0eee9] py-[9px]" key={category.id}><div className="grid min-w-0 gap-1"><strong className="text-[11px]">{category.name}</strong><small className="overflow-hidden text-ellipsis whitespace-nowrap text-[10px] text-muted">{category.description || 'No description'}</small></div><div className="flex shrink-0 gap-2.5">{canEdit && <button className={textButtonStyles} onClick={() => { setEditing(category); setName(category.name); setDescription(category.description ?? ''); }}>Edit</button>}{canDelete && <button className={`${textButtonStyles} text-danger`} onClick={() => { if (window.confirm(`Delete category "${category.name}"?`)) deleteMutation.mutate(category.id); }}>Delete</button>}</div></div>)}</div>
      )}
    </section>
  );
}

function RoleManager() {
  const granted = useUser((state) => state.permissions);
  const currentUser = useUser((state) => state.user);
  const queryClient = useQueryClient();
  const canView = hasPermission(granted, permissions.rolesView);
  const canCreate = hasPermission(granted, permissions.rolesCreate);
  const canAssign = hasPermission(granted, permissions.rolesAssign);
  const [name, setName] = useState('');
  const [description, setDescription] = useState('');
  const [selectedRole, setSelectedRole] = useState<number | null>(null);
  const [selectedPermissions, setSelectedPermissions] = useState<string[]>([]);
  const { data: roles = [], isPending: rolesPending, isError: rolesError } = useQuery({ queryKey: ['roles'], queryFn: getRoles, enabled: canView });
  const permissionQuery = useQuery({ queryKey: ['permissions'], queryFn: getPermissions, enabled: canView });
  const permissionList = permissionQuery.data ?? [];
  const refresh = () => {
    void queryClient.invalidateQueries({ queryKey: ['roles'] });
    setName('');
    setDescription('');
  };
  const createMutation = useMutation({
    mutationFn: () => createRole({ name: name.trim(), description: description.trim() || null }),
    onSuccess: (role) => { refresh(); setSelectedRole(role.id); setSelectedPermissions(role.permissions); toast.success('Role created.'); },
    onError: (error) => toast.error(getApiErrorMessage(error, 'Could not create this role.')),
  });
  const assignMutation = useMutation({
    mutationFn: () => selectedRole === null ? Promise.reject(new Error('Choose a role.')) : setRolePermissions(selectedRole, { permissionNames: selectedPermissions }),
    onSuccess: () => { void queryClient.invalidateQueries({ queryKey: ['roles'] }); toast.success('Role permissions saved.'); },
    onError: (error) => toast.error(getApiErrorMessage(error, 'Could not save role permissions.')),
  });
  const deleteMutation = useMutation({
    mutationFn: deleteRole,
    onSuccess: (_result, roleId) => {
      void queryClient.invalidateQueries({ queryKey: ['roles'] });
      if (selectedRole === roleId) {
        setSelectedRole(null);
        setSelectedPermissions([]);
      }
      toast.success('Role deleted.');
    },
    onError: (error) => toast.error(getApiErrorMessage(error, 'Could not delete this role.')),
  });
  const selectRole = (role: Role) => { setSelectedRole(role.id); setSelectedPermissions(role.permissions); };
  const selectedRoleData = roles.find((role) => role.id === selectedRole);
  const protectedRole = selectedRoleData !== undefined &&
    (isDefaultRole(selectedRoleData.name) || currentUser?.roles.includes(selectedRoleData.name));
  const togglePermission = (permissionName: string) => setSelectedPermissions((current) =>
    current.includes(permissionName) ? current.filter((value) => value !== permissionName) : [...current, permissionName]);

  if (!canView && !canCreate && !canAssign) return null;
  return (
    <section className={panelStyles}>
      <div className={panelHeadingStyles}><div><p className={`${eyebrowStyles} mb-[5px]`}>ACCESS CONTROL</p><h2 className="m-0 flex items-center gap-[9px] text-[19px] font-semibold"><Shield size={20} className="text-violet" /> Roles & permissions</h2></div></div>
      {!canView ? <div className={noticeStyles}>You have role management actions, but not permission to browse the role catalog.</div> : rolesError ? <div className={errorNoticeStyles}>Roles couldn’t be loaded.</div> : rolesPending ? <div className={mutedStyles}>Loading roles…</div> : (
        <div className="grid grid-cols-[225px_minmax(0,1fr)] gap-[18px] max-[650px]:grid-cols-1">
          <div className="grid content-start gap-[5px] max-[650px]:grid-cols-2">
            {roles.map((role) => {
              const protectedRole = isDefaultRole(role.name) || currentUser?.roles.includes(role.name);
              return <div className="flex items-center gap-1.5" key={role.id}>
                <button className={`flex min-w-0 flex-1 items-center justify-between rounded-[9px] border p-[11px] text-left ${selectedRole === role.id ? 'border-[#dfd6ff] bg-[#f5f2ff] text-violet' : 'border-transparent bg-[#f7f6f3] text-[#77736d]'}`} onClick={() => selectRole(role)}>
                  <span className="grid gap-1"><strong className="text-[11px]">{role.name}{isDefaultRole(role.name) && <small className="ml-1.5 w-max rounded-full bg-[#ede9f8] px-[5px] py-0.5 text-[8px] text-[#6b5b9c]">Built-in</small>}</strong><small className="text-[9px]">{role.permissions.length} permissions</small></span>
                  <KeyRound size={16} />
                </button>
                {canAssign && !protectedRole && <button className={`${iconButtonStyles} text-danger`} disabled={deleteMutation.isPending} aria-label={`Delete ${role.name} role`} title={`Delete ${role.name} role`} onClick={() => {
                  if (window.confirm(`Delete the "${role.name}" role?`)) deleteMutation.mutate(role.id);
                }}><Trash2 size={16} /></button>}
              </div>;
            })}
            {!roles.length && <p className={`${mutedStyles} max-[650px]:col-span-2`}>No roles created yet.</p>}
          </div>
          <div>
            {canCreate && <form className="flex items-center gap-2 rounded-[9px] border border-[#eeece7] p-2.5 max-[650px]:items-stretch max-[650px]:flex-col" onSubmit={(event) => { event.preventDefault(); createMutation.mutate(); }}>
              <input className={`${formControlStyles} px-[9px] py-2 text-[10px]`} required maxLength={50} placeholder="New role name" value={name} onChange={(e) => setName(e.target.value)} />
              <input className={`${formControlStyles} px-[9px] py-2 text-[10px]`} maxLength={255} placeholder="Description" value={description} onChange={(e) => setDescription(e.target.value)} />
              <button className={`${darkButtonStyles} ${smallButtonStyles} shrink-0`} disabled={createMutation.isPending}><Plus size={15} /> Create</button>
            </form>}
            {selectedRole !== null && canAssign ? (
              <div className="mt-[13px]">
                <div className="mb-2.5 flex items-center justify-between gap-[14px] max-[650px]:items-start max-[650px]:flex-col"><div><h3 className="mb-1 mt-0 text-[13px] font-semibold">Assign permissions</h3><p className="m-0 text-[10px] text-muted">Selected role: {selectedRoleData?.name ?? 'Role'}</p></div>{!protectedRole && <button className={`${primaryButtonStyles} ${smallButtonStyles}`} onClick={() => assignMutation.mutate()} disabled={assignMutation.isPending || permissionQuery.isError || permissionQuery.isPending}>{assignMutation.isPending ? 'Saving…' : 'Save permissions'}</button>}</div>
                {protectedRole && <div className={`${noticeStyles} mb-2`}>Permissions for built-in roles and roles assigned to your account cannot be changed.</div>}
                {permissionQuery.isError ? <div className={errorNoticeStyles}>The permission catalog could not be loaded. Existing role permissions have not been changed.</div> : <div className="grid max-h-[350px] grid-cols-2 gap-1.5 overflow-auto max-[650px]:grid-cols-1">{permissionList.map((permission: Permission) => <label className="flex cursor-pointer items-start gap-2 rounded-lg border border-[#efede8] p-[9px]" key={permission.id}><input className="mt-0.5 accent-violet disabled:cursor-not-allowed" type="checkbox" disabled={protectedRole} checked={selectedPermissions.includes(permission.name)} onChange={() => togglePermission(permission.name)} /><span className="grid min-w-0 gap-1"><strong className="break-all text-[9px]">{permission.name}</strong><small className="text-[9px] text-muted">{permission.description || 'No description'}</small></span></label>)}</div>}
              </div>
            ) : <div className={`${emptyInlineStyles} min-h-[175px]`}><KeyRound size={23} className="text-[#9c88e7]" /><strong className="text-[13px] text-[#45413c]">Select a role to manage access</strong><span className="max-w-[300px] text-[11px] leading-[1.5] text-muted">Permissions determine which parts of the workspace a role can use.</span></div>}
          </div>
        </div>
      )}
    </section>
  );
}

function UserManager() {
  const granted = useUser((state) => state.permissions);
  const currentUser = useUser((state) => state.user);
  const canViewRoles = granted.includes('roles:view');
  const queryClient = useQueryClient();
  const [selectedRoles, setSelectedRoles] = useState<Record<number, string[]>>({});
  const { data: users = [], isPending, isError } = useQuery({ queryKey: ['users'], queryFn: getUsers, enabled: granted.includes('users:view') });
  const rolesQuery = useQuery({ queryKey: ['roles'], queryFn: getRoles, enabled: granted.includes('users:view') && canViewRoles });
  const roles = rolesQuery.data?.filter((role) => role.isActive) ?? [];
  const mutation = useMutation({
    mutationFn: ({ id, roles }: { id: number; roles: string[] }) => updateUserRoles(id, { roles }),
    onSuccess: (_user, variables) => {
      void queryClient.invalidateQueries({ queryKey: ['users'] });
      setSelectedRoles((current) => {
        const next = { ...current };
        delete next[variables.id];
        return next;
      });
      toast.success('User roles updated.');
    },
    onError: (error) => toast.error(getApiErrorMessage(error, 'Could not update this user’s roles.')),
  });
  const getSelectedRoles = (user: User) => selectedRoles[user.id] ?? user.roles;
  const toggleUserRole = (user: User, roleName: string) => {
    const current = getSelectedRoles(user);
    setSelectedRoles((selections) => ({
      ...selections,
      [user.id]: current.includes(roleName)
        ? current.filter((name) => name !== roleName)
        : [...current, roleName],
    }));
  };
  const hasRoleChanges = (user: User) => {
    const currentRoles = [...user.roles].sort();
    const draftRoles = [...getSelectedRoles(user)].sort();
    return currentRoles.length !== draftRoles.length ||
      currentRoles.some((role, index) => role !== draftRoles[index]);
  };
  if (!granted.includes('users:view')) return null;
  return (
    <section className={panelStyles}>
      <div className={panelHeadingStyles}><div><p className={`${eyebrowStyles} mb-[5px]`}>PEOPLE</p><h2 className="m-0 flex items-center gap-[9px] text-[19px] font-semibold"><Users size={20} className="text-violet" /> User access</h2></div></div>
      {isPending ? <div className={mutedStyles}>Loading users…</div> : isError ? <div className={errorNoticeStyles}>You need the administrator role to manage users.</div> : (
        <>{!canViewRoles ? <div className={`${noticeStyles} mb-2`}>You also need roles:view to load assignable roles.</div> : rolesQuery.isError && <div className={`${errorNoticeStyles} mb-2`}>The role catalog could not be loaded; role assignment is unavailable.</div>}<div className="grid">{users.map((user: User) => {
          const isSelf = user.id === currentUser?.id;
          const assignedRoles = getSelectedRoles(user);
          const canSave = hasRoleChanges(user) && assignedRoles.length > 0;
          return <div className="flex min-h-[53px] items-start justify-between gap-[14px] border-t border-[#f0eee9] py-[9px] max-[650px]:flex-col" key={user.id}>
            <div className="grid min-w-0 flex-[0_0_180px] gap-1"><strong className="flex items-center gap-[5px] text-[11px]">{user.fullName}{isSelf && <small className="ml-1.5 w-max rounded-full bg-[#ede9f8] px-[5px] py-0.5 text-[8px] text-[#6b5b9c]">You</small>}</strong><small className="overflow-hidden text-ellipsis whitespace-nowrap text-[10px] text-muted">{user.email}</small></div>
            <div className="grid min-w-0 justify-items-end gap-2 max-[650px]:w-full max-[650px]:justify-items-start">
              <div className="flex flex-wrap justify-end gap-1.5 max-[650px]:justify-start">{roles.map((role) => <label className="inline-flex cursor-pointer items-center gap-[5px] rounded-[7px] border border-[#efede8] px-2 py-[5px] text-[10px] text-[#625f59]" key={role.id}>
                <input className="m-0 accent-violet disabled:cursor-not-allowed" type="checkbox" checked={assignedRoles.includes(role.name)} disabled={isSelf || !canViewRoles || rolesQuery.isError || mutation.isPending} onChange={() => toggleUserRole(user, role.name)} />
                <span>{role.name}</span>
              </label>)}</div>
              {isSelf ? <small className={mutedStyles}>You cannot change your own roles.</small> : <button className={`${outlineButtonStyles} ${smallButtonStyles}`} disabled={!canSave || mutation.isPending || !canViewRoles || rolesQuery.isError} onClick={() => mutation.mutate({ id: user.id, roles: assignedRoles })}>{mutation.isPending && mutation.variables?.id === user.id ? 'Saving…' : 'Save roles'}</button>}
            </div>
          </div>;
        })}</div></>
      )}
    </section>
  );
}

function RegistrationManager() {
  const granted = useUser((state) => state.permissions);
  const queryClient = useQueryClient();
  const { data: registrations = [], isPending, isError } = useQuery({
    queryKey: ['all-registrations'],
    queryFn: getAllRegistrations,
    enabled: hasPermission(granted, permissions.registrationsAll),
  });
  const canCancel = hasPermission(granted, permissions.registrationsDeleteAll);
  const mutation = useMutation({
    mutationFn: cancelRegistration,
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: ['all-registrations'] });
      toast.success('Registration cancelled.');
    },
    onError: (error) => toast.error(getApiErrorMessage(error, 'Could not cancel this registration.')),
  });
  if (!hasPermission(granted, permissions.registrationsAll)) return null;
  return (
    <section className={panelStyles}>
      <div className={panelHeadingStyles}><div><p className={`${eyebrowStyles} mb-[5px]`}>ATTENDEE ACTIVITY</p><h2 className="m-0 flex items-center gap-[9px] text-[19px] font-semibold"><Users size={20} className="text-violet" /> All registrations</h2></div></div>
      {isPending ? <div className={mutedStyles}>Loading registrations…</div> : isError ? <div className={errorNoticeStyles}>Registrations couldn’t be loaded.</div> : registrations.length ? (
        <div className="grid">{registrations.map((item: Registration) => <div className="flex min-h-[53px] items-center justify-between gap-[14px] border-t border-[#f0eee9] py-[9px] max-[650px]:items-start" key={item.id}>
          <div className="grid min-w-0 gap-1"><strong className="text-[11px]">{item.eventTitle}</strong><small className="overflow-hidden text-ellipsis whitespace-nowrap text-[10px] text-muted">{item.ticketName} · Attendee #{item.userId} · {item.quantity} {item.quantity === 1 ? 'ticket' : 'tickets'}</small></div>
          <span className="shrink-0 text-[10px] font-bold text-[#59564f]">{`$${item.totalPrice.toFixed(2)} · ${item.status}`}</span>
          {canCancel && item.status.toLowerCase() !== 'cancelled' && <button className={`${textButtonStyles} text-danger`} disabled={mutation.isPending} onClick={() => { if (window.confirm(`Cancel registration #${item.id}?`)) mutation.mutate(item.id); }}>Cancel</button>}
        </div>)}</div>
      ) : <div className={`${emptyInlineStyles} min-h-[175px]`}><Users size={23} className="text-[#9c88e7]" /><strong className="text-[13px] text-[#45413c]">No registrations yet</strong></div>}
    </section>
  );
}

export default function AdminPage() {
  const granted = useUser((state) => state.permissions);
  const showRoles = hasPermission(granted, [...permissions.rolesView, ...permissions.rolesCreate, ...permissions.rolesAssign]);
  const showCategories = hasPermission(granted, [...permissions.categoriesView, ...permissions.categoriesCreate, ...permissions.categoriesUpdate, ...permissions.categoriesDelete]);
  const showUsers = granted.includes('users:view');
  const showRegistrations = hasPermission(granted, permissions.registrationsAll);
  return (
    <div className="grid gap-4 pt-10 max-[650px]:pt-6">
      <section className="mb-0 flex min-h-[150px] items-center justify-between gap-[25px] rounded-[17px] bg-[linear-gradient(112deg,#282738,#45416f_63%,#715bd0)] px-[31px] py-[27px] text-white max-[650px]:flex-col max-[650px]:items-start max-[650px]:p-[22px]"><div><p className={`${eyebrowStyles} text-[#c9c1ef]`}>WORKSPACE SETTINGS</p><h1 className="mb-2 mt-0 text-[clamp(27px,4vw,39px)] font-semibold tracking-[-.06em]">Keep things in order.</h1><p className="m-0 text-xs text-[#d1cfdd]">Manage your event catalogue, access rules, and people.</p></div></section>
      {showCategories && <CategoryManager />}
      {showRoles && <RoleManager />}
      {showUsers && <UserManager />}
      {showRegistrations && <RegistrationManager />}
      {!showCategories && !showRoles && !showUsers && !showRegistrations && <div className={noticeStyles}>No administration features are available for this account.</div>}
    </div>
  );
}
