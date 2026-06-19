using InfoTrack.Core.Solicitors;
using InfoTrack.Infrastructure.Persistence.Entities;

namespace InfoTrack.Infrastructure.Persistence;

/// <summary>Maps between the persisted <see cref="SolicitorRecordEntity"/> and the domain <see cref="Solicitor"/>.</summary>
internal static class SolicitorMapper
{
    public static SolicitorRecordEntity ToEntity(Solicitor solicitor) => new()
    {
        Id = Guid.CreateVersion7(),
        Name = solicitor.Name,
        Location = solicitor.Location,
        Address = solicitor.Address,
        PhoneNumber = solicitor.PhoneNumber,
        Website = solicitor.Website,
        ProfilePath = solicitor.ProfilePath,
        Description = solicitor.Description,
        Stars = solicitor.Rating?.Stars,
        ReviewCount = solicitor.Rating?.ReviewCount,
        QualityMarks = [.. solicitor.QualityMarks],
    };

    public static Solicitor ToDomain(SolicitorRecordEntity entity) => new()
    {
        Name = entity.Name,
        Location = entity.Location,
        Address = entity.Address,
        PhoneNumber = entity.PhoneNumber,
        Website = entity.Website,
        ProfilePath = entity.ProfilePath,
        Description = entity.Description,
        Rating = entity.Stars is { } stars ? new Rating(stars, entity.ReviewCount ?? 0) : null,
        QualityMarks = entity.QualityMarks,
    };
}
