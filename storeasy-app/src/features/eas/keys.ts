// Query keys of the EAS screens.
export const easKeys = {
  all: ['eas'] as const,
  connection: (organizationId: number) => ['eas', 'connection', organizationId] as const,
  app: (organizationId: number, appId: number) => ['eas', 'app', organizationId, appId] as const,
  projects: (organizationId: number, appId: number) => ['eas', 'projects', organizationId, appId] as const,
  usage: (organizationId: number, appId: number) => ['eas', 'usage', organizationId, appId] as const,
  preflight: (organizationId: number, appId: number, profile: string, gitRef: string) =>
    ['eas', 'preflight', organizationId, appId, profile, gitRef] as const,
  settings: (organizationId: number) => ['eas', 'settings', organizationId] as const,
  profiles: (organizationId: number, appId: number, gitRef: string) => ['eas', 'profiles', organizationId, appId, gitRef] as const,
}
