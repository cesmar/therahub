using TheraHub.Domain.Common;

namespace TheraHub.Domain.Entities;

public class Practice : BaseAuditableEntity
{
    public int Id { get; private set; }
    public Guid PublicId { get; private set; }
    public string Name { get; private set; }
    public string? TaxId { get; private set; }
    public string? Email { get; private set; }
    public string? Phone { get; private set; }
    public int? PhoneCountryId { get; private set; }

    // Same values as the database defaults. They are set here (not via HasDefaultValue) so EF always
    // sends the explicit value, even when it is 0.
    public short PrepaymentHours { get; private set; } = 24;
    public short CancellationNoticeHours { get; private set; } = 24;
    public byte LateToleranceMinutes { get; private set; } = 20;

    public short NoteEditWindowHours { get; private set; }
    public short AddendumEditWindowHours { get; private set; }
    public string RecordCodeFormat { get; private set; }
    public byte RecordNumberDigits { get; private set; }

    public Practice(
        string name,
        short noteEditWindowHours,
        short addendumEditWindowHours,
        string recordCodeFormat,
        byte recordNumberDigits)
    {
        Name = name;
        NoteEditWindowHours = noteEditWindowHours;
        AddendumEditWindowHours = addendumEditWindowHours;
        RecordCodeFormat = recordCodeFormat;
        RecordNumberDigits = recordNumberDigits;
    }

    public void Rename(string name) => Name = name;
}
