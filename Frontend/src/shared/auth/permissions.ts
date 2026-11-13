export const permissions = {
  eventsView: ["events:view", "events:view:own"],
  eventsCreate: ["events:create"],
  eventsUpdate: ["events:update", "events:update:own"],
  eventsDelete: ["events:delete", "events:delete:own"],
  categoriesView: ["categories:view"],
  categoriesCreate: ["categories:create"],
  categoriesUpdate: ["categories:update"],
  categoriesDelete: ["categories:delete"],
  registrationsView: ["registrations:view", "registrations:view:own"],
  registrationsAll: ["registrations:view"],
  registrationsCreate: ["registrations:create"],
  registrationsDelete: ["registrations:delete", "registrations:delete:own"],
  registrationsDeleteAll: ["registrations:delete"],
  rolesView: ["roles:view"],
  rolesCreate: ["roles:create"],
  rolesAssign: ["roles:assign-permissions"],
} as const;

export const hasPermission = (granted: string[], choices: readonly string[]) =>
  choices.some((permission) => granted.includes(permission));
