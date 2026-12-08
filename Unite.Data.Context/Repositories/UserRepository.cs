using Microsoft.EntityFrameworkCore;
using Unite.Data.Entities.Donors;
using Unite.Data.Entities.Images;
using Unite.Data.Entities.Images.Enums;
using Unite.Data.Entities.Specimens;
using Unite.Data.Entities.Specimens.Enums;

namespace Unite.Data.Context.Repositories;

/// <summary>
/// Finds data accessible to users, by their Identity user IDs.
/// A user can access the data of public projects and of projects the user is assigned to (through the data user).
/// Data of a donor, its images and specimens are accessible if at least one project of the donor is accessible.
/// </summary>
public class UserRepository : Repository
{
    public UserRepository(IDbContextFactory<DomainDbContext> dbContextFactory) : base(dbContextFactory)
    {
    }


    public async Task<int[]> GetRelatedProjects(IEnumerable<int> ids)
    {
        using var dbContext = _dbContextFactory.CreateDbContext();

        return await GetAccessibleProjects(dbContext, ids)
            .Select(project => project.Id)
            .ToArrayAsync();
    }

    public async Task<int[]> GetRelatedDonors(IEnumerable<int> ids)
    {
        using var dbContext = _dbContextFactory.CreateDbContext();

        return await GetAccessibleDonors(dbContext, ids)
            .ToArrayAsync();
    }

    public async Task<int[]> GetRelatedImages(IEnumerable<int> ids, ImageType? typeId = null)
    {
        using var dbContext = _dbContextFactory.CreateDbContext();

        var donors = GetAccessibleDonors(dbContext, ids);

        return await dbContext.Set<Image>()
            .AsNoTracking()
            .Where(image => typeId == null || image.TypeId == typeId)
            .Where(image => donors.Contains(image.DonorId))
            .Select(image => image.Id)
            .ToArrayAsync();
    }

    public async Task<int[]> GetRelatedSpecimens(IEnumerable<int> ids, SpecimenType? typeId = null)
    {
        using var dbContext = _dbContextFactory.CreateDbContext();

        var donors = GetAccessibleDonors(dbContext, ids);

        return await dbContext.Set<Specimen>()
            .AsNoTracking()
            .Where(specimen => typeId == null || specimen.TypeId == typeId)
            .Where(specimen => donors.Contains(specimen.DonorId))
            .Select(specimen => specimen.Id)
            .ToArrayAsync();
    }


    private static IQueryable<Project> GetAccessibleProjects(DomainDbContext dbContext, IEnumerable<int> ids)
    {
        return dbContext.Set<Project>()
            .AsNoTracking()
            .Where(project => project.IsPublic || project.ProjectUsers.Any(projectUser => ids.Contains(projectUser.User.UserId)));
    }

    private static IQueryable<int> GetAccessibleDonors(DomainDbContext dbContext, IEnumerable<int> ids)
    {
        var projects = GetAccessibleProjects(dbContext, ids).Select(project => project.Id);

        return dbContext.Set<ProjectDonor>()
            .AsNoTracking()
            .Where(projectDonor => projects.Contains(projectDonor.ProjectId))
            .Select(projectDonor => projectDonor.DonorId)
            .Distinct();
    }
}
