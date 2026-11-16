namespace ApiServer.Common;

public class ApplicationRoute
{
    public const string Root = "api";
    public const string version1 = "/v1";
    public const string demo = "/demo";

    // Backend status: the frontend calls this once at startup to confirm the API is reachable and to read its version.
    public static class SystemRoutes
    {
        public const string SystemRouteRoot = ApplicationRoute.Root + version1 + "/system";
        public const string Version = "version";
    };

    //------------------------------------------> DEMO <--------------------------------------------------------
    // Reference module: the pattern every new module copies (CLAUDE.md, "Rule: new TblModel given for development").
    public static class NotesRoutes
    {
        public const string NotesRouteRoot = ApplicationRoute.Root + version1 + demo + "/notes";
        public const string SaveNotes = "create-notes";
        public const string GetAllNotes = "get-all-notes";
        public const string GetNotesById = "get-notes-by-id/{noteId}";
        public const string UpdateNotes = "update-notes";
        public const string DeleteNotesById = "delete-notes";
    }

    // Module route classes are added here per stage (pattern: see CLAUDE.md, step 22).
}
