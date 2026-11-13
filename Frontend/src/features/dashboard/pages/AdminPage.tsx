import { useState, type FormEvent } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { KeyRound, Plus, Shield, Tag, Users, X } from 'lucide-react';
import toast from 'react-hot-toast';
import { deleteCategory, getCategories, saveCategory } from '../../../services/eventService';
import { cancelRegistration, getAllRegistrations } from '../../../services/registrationService';
import { createRole, getPermissions, getRoles, setRolePermissions } from '../../../services/roleService';
import { getUsers, updateUserRole } from '../../../services/userService';
import { hasPermission, permissions } from '../../../shared/auth/permissions';
import type { Category, Permission, Registration, Role } from '../../../shared/types/EventTypes';
import type { User } from '../../../shared/types/User';
import { useUser } from '../../../shared/store/userStore';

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
    onError: () => toast.error('Could not save this category.'),
  });
  const deleteMutation = useMutation({
    mutationFn: deleteCategory,
    onSuccess: refresh,
    onError: () => toast.error('Could not delete the category. It may still be in use.'),
  });
  const submit = (event: FormEvent) => { event.preventDefault(); saveMutation.mutate(); };

  if (!hasPermission(granted, [...permissions.categoriesView, ...permissions.categoriesCreate, ...permissions.categoriesUpdate, ...permissions.categoriesDelete])) return null;
  return (
    <section className="panel admin-panel">
      <div className="panel-heading"><div><p className="eyebrow">EVENT TAXONOMY</p><h2><Tag size={20} /> Categories</h2></div></div>
      {(canCreate || (editing && canEdit)) && <form className="inline-form category-form" onSubmit={submit}>
        <input required maxLength={100} placeholder="Category name" value={name} onChange={(e) => setName(e.target.value)} />
        <input maxLength={255} placeholder="Short description (optional)" value={description} onChange={(e) => setDescription(e.target.value)} />
        <button className="button button-dark button-small" disabled={saveMutation.isPending}>{editing ? 'Save' : 'Add category'}</button>
        {editing && <button type="button" className="icon-button" onClick={clearForm} aria-label="Cancel edit"><X size={17} /></button>}
      </form>}
      {isPending ? <div className="muted-copy">Loading categories…</div> : isError ? <div className="notice notice-error">You don’t have access to view categories.</div> : (
        <div className="admin-list">{categories.map((category) => <div className="admin-list-row" key={category.id}><div><strong>{category.name}</strong><small>{category.description || 'No description'}</small></div><div className="row-actions">{canEdit && <button className="text-button" onClick={() => { setEditing(category); setName(category.name); setDescription(category.description ?? ''); }}>Edit</button>}{canDelete && <button className="text-button danger-text" onClick={() => { if (window.confirm(`Delete category "${category.name}"?`)) deleteMutation.mutate(category.id); }}>Delete</button>}</div></div>)}</div>
      )}
    </section>
  );
}

function RoleManager() {
  const granted = useUser((state) => state.permissions);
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
    onError: () => toast.error('Could not create this role.'),
  });
  const assignMutation = useMutation({
    mutationFn: () => selectedRole === null ? Promise.reject(new Error('Choose a role.')) : setRolePermissions(selectedRole, { permissionNames: selectedPermissions }),
    onSuccess: () => { void queryClient.invalidateQueries({ queryKey: ['roles'] }); toast.success('Role permissions saved.'); },
    onError: () => toast.error('Could not save role permissions.'),
  });
  const selectRole = (role: Role) => { setSelectedRole(role.id); setSelectedPermissions(role.permissions); };
  const togglePermission = (permissionName: string) => setSelectedPermissions((current) =>
    current.includes(permissionName) ? current.filter((value) => value !== permissionName) : [...current, permissionName]);

  if (!canView && !canCreate && !canAssign) return null;
  return (
    <section className="panel admin-panel">
      <div className="panel-heading"><div><p className="eyebrow">ACCESS CONTROL</p><h2><Shield size={20} /> Roles & permissions</h2></div></div>
      {!canView ? <div className="notice">You have role management actions, but not permission to browse the role catalog.</div> : rolesError ? <div className="notice notice-error">Roles couldn’t be loaded.</div> : rolesPending ? <div className="muted-copy">Loading roles…</div> : (
        <div className="role-layout">
          <div className="role-list">
            {roles.map((role) => <button key={role.id} className={`role-choice ${selectedRole === role.id ? 'active' : ''}`} onClick={() => selectRole(role)}><span><strong>{role.name}</strong><small>{role.permissions.length} permissions</small></span><KeyRound size={16} /></button>)}
            {!roles.length && <p className="muted-copy">No roles created yet.</p>}
          </div>
          <div className="role-details">
            {canCreate && <form className="inline-form role-create-form" onSubmit={(event) => { event.preventDefault(); createMutation.mutate(); }}>
              <input required maxLength={50} placeholder="New role name" value={name} onChange={(e) => setName(e.target.value)} />
              <input maxLength={255} placeholder="Description" value={description} onChange={(e) => setDescription(e.target.value)} />
              <button className="button button-dark button-small" disabled={createMutation.isPending}><Plus size={15} /> Create</button>
            </form>}
            {selectedRole !== null && canAssign ? (
              <div className="permission-editor"><div className="permission-editor-heading"><div><h3>Assign permissions</h3><p>Selected role: {roles.find((role) => role.id === selectedRole)?.name ?? 'New role'}</p></div><button className="button button-primary button-small" onClick={() => assignMutation.mutate()} disabled={assignMutation.isPending || permissionQuery.isError || permissionQuery.isPending}>{assignMutation.isPending ? 'Saving…' : 'Save permissions'}</button></div>
                {permissionQuery.isError ? <div className="notice notice-error">The permission catalog could not be loaded. Existing role permissions have not been changed.</div> : <div className="permission-grid">{permissionList.map((permission: Permission) => <label className="permission-option" key={permission.id}><input type="checkbox" checked={selectedPermissions.includes(permission.name)} onChange={() => togglePermission(permission.name)} /><span><strong>{permission.name}</strong><small>{permission.description || 'No description'}</small></span></label>)}</div>}
              </div>
            ) : <div className="empty-inline"><KeyRound size={23} /><strong>Select a role to manage access</strong><span>Permissions determine which parts of the workspace a role can use.</span></div>}
          </div>
        </div>
      )}
    </section>
  );
}

function UserManager() {
  const granted = useUser((state) => state.permissions);
  const canViewRoles = granted.includes('roles:view');
  const queryClient = useQueryClient();
  const { data: users = [], isPending, isError } = useQuery({ queryKey: ['users'], queryFn: getUsers, enabled: granted.includes('users:view') });
  const rolesQuery = useQuery({ queryKey: ['roles'], queryFn: getRoles, enabled: granted.includes('users:view') && canViewRoles });
  const roles = rolesQuery.data ?? [];
  const mutation = useMutation({
    mutationFn: ({ id, role }: { id: number; role: string }) => updateUserRole(id, { role }),
    onSuccess: () => { void queryClient.invalidateQueries({ queryKey: ['users'] }); toast.success('User role updated.'); },
    onError: () => toast.error('Could not update this user’s role.'),
  });
  if (!granted.includes('users:view')) return null;
  return (
    <section className="panel admin-panel">
      <div className="panel-heading"><div><p className="eyebrow">PEOPLE</p><h2><Users size={20} /> User access</h2></div></div>
      {isPending ? <div className="muted-copy">Loading users…</div> : isError ? <div className="notice notice-error">You need the administrator role to manage users.</div> : (
        <>{!canViewRoles ? <div className="notice">You also need roles:view to load assignable roles.</div> : rolesQuery.isError && <div className="notice notice-error">The role catalog could not be loaded; role assignment is unavailable.</div>}<div className="admin-list">{users.map((user: User) => <div className="admin-list-row" key={user.id}><div><strong>{user.fullName}</strong><small>{user.email}</small></div><select disabled={!canViewRoles || rolesQuery.isError || !roles.length || mutation.isPending} aria-label={`Role for ${user.fullName}`} defaultValue="" onChange={(event) => { if (event.target.value) mutation.mutate({ id: user.id, role: event.target.value }); }}><option value="" disabled>Assign role</option>{roles.map((role) => <option value={role.name} key={role.id}>{role.name}</option>)}</select></div>)}</div></>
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
    onError: () => toast.error('Could not cancel this registration.'),
  });
  if (!hasPermission(granted, permissions.registrationsAll)) return null;
  return (
    <section className="panel admin-panel">
      <div className="panel-heading"><div><p className="eyebrow">ATTENDEE ACTIVITY</p><h2><Users size={20} /> All registrations</h2></div></div>
      {isPending ? <div className="muted-copy">Loading registrations…</div> : isError ? <div className="notice notice-error">Registrations couldn’t be loaded.</div> : registrations.length ? (
        <div className="admin-list">{registrations.map((item: Registration) => <div className="admin-list-row registration-admin-row" key={item.id}>
          <div><strong>{item.eventTitle}</strong><small>{item.ticketName} · Attendee #{item.userId} · {item.quantity} {item.quantity === 1 ? 'ticket' : 'tickets'}</small></div>
          <span className="registration-admin-total">${item.totalPrice.toFixed(2)} · {item.status}</span>
          {canCancel && item.status.toLowerCase() !== 'cancelled' && <button className="text-button danger-text" disabled={mutation.isPending} onClick={() => { if (window.confirm(`Cancel registration #${item.id}?`)) mutation.mutate(item.id); }}>Cancel</button>}
        </div>)}</div>
      ) : <div className="empty-inline"><Users size={23} /><strong>No registrations yet</strong></div>}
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
    <div className="workspace-page admin-page">
      <section className="workspace-welcome"><div><p className="eyebrow">WORKSPACE SETTINGS</p><h1>Keep things in order.</h1><p>Manage your event catalogue, access rules, and people.</p></div></section>
      {showCategories && <CategoryManager />}
      {showRoles && <RoleManager />}
      {showUsers && <UserManager />}
      {showRegistrations && <RegistrationManager />}
      {!showCategories && !showRoles && !showUsers && !showRegistrations && <div className="notice">No administration features are available for this account.</div>}
    </div>
  );
}
