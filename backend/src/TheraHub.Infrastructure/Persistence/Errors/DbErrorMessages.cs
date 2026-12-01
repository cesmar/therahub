namespace TheraHub.Infrastructure.Persistence.Errors;

internal static class DbErrorMessages
{
    /// <summary>Business rules raised by database triggers (THROW 50001–50010).</summary>
    public static readonly IReadOnlyDictionary<int, (string Code, string Message)> Triggers =
        new Dictionary<int, (string Code, string Message)>
        {
            [50001] = ("client-system.psychologist-history", "No se pudo cambiar el psicólogo: primero debe registrarse el cambio en el historial."),
            [50002] = ("note.closed", "La nota de sesión está cerrada. Registra los cambios como adenda."),
            [50003] = ("note.window-extension", "No se puede ampliar la ventana de edición de la nota; solo adelantar su cierre."),
            [50004] = ("note-addendum.closed", "La adenda está cerrada. Registra una nueva adenda."),
            [50005] = ("note-addendum.window-extension", "No se puede ampliar la ventana de edición de la adenda; solo adelantar su cierre."),
            [50006] = ("individual-intake.closed", "La ficha de primera sesión está cerrada. Registra los cambios como adenda de la historia."),
            [50007] = ("systemic-intake.closed", "La ficha de entrevista inicial está cerrada. Registra los cambios como adenda de la historia."),
            [50008] = ("record-addendum.closed", "La adenda de la historia está cerrada. Registra una nueva adenda."),
            [50009] = ("record-addendum.window-extension", "No se puede ampliar la ventana de edición de la adenda; solo adelantar su cierre."),
            [50010] = ("record.origin-immutable", "El origen del registro (migrado o en vivo) no se puede cambiar.")
        };

    /// <summary>Unique indexes that map to a form field (reported as a validation error).</summary>
    public static readonly IReadOnlyDictionary<string, (string Field, string Message)> UniqueIndexes =
        new Dictionary<string, (string Field, string Message)>(StringComparer.OrdinalIgnoreCase)
        {
            ["UX_AppUser_UserName"] = ("userName", "El nombre de usuario ya está registrado."),
            ["UX_AppUser_Email"] = ("email", "El correo ya está registrado."),
            ["UX_Psychologist_PracticeId_LicenseNumber"] = ("licenseNumber", "El número de colegiatura ya está registrado en el consultorio.")
        };

    public const string DuplicateCode = "db.duplicate";
    public const string DuplicateMessage = "El registro ya existe.";
    public const string ConstraintCode = "db.constraint";
    public const string ConstraintMessage = "La operación no cumple una regla de los datos.";
}
