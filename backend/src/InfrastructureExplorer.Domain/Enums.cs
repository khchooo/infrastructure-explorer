namespace InfrastructureExplorer.Domain;

public enum DataClassification
{
    Internal = 0,
    Restricted = 1,
    HighlyRestricted = 2
}

public enum WorkspaceRole
{
    Viewer = 0,
    Editor = 1,
    Admin = 2
}

public enum RecordLifecycle
{
    Active = 0,
    Retired = 1
}
