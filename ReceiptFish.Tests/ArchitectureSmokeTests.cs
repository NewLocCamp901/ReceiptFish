using Microsoft.EntityFrameworkCore;
using ReceiptFish.Infrastructure.Data;
using ReceiptFish.Web.Infrastructure.Bootstrap;
using ReceiptFish.Web.Infrastructure.Persistence.Entities;
using ReceiptFish.Web.Infrastructure.Persistence.Enums;
using Xunit;

namespace ReceiptFish.Tests;

public sealed class ArchitectureSmokeTests
{
    [Fact]
    public void SolutionStructure_IsAccessible()
    {
        Assert.True(true);
    }

    [Fact]
    public void AppDbContext_CanBeConstructed()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>().Options;
        using var context = new AppDbContext(options);

        Assert.NotNull(context);
    }

    [Fact]
    public void BootstrapAdminOptions_UsesExpectedSectionName()
    {
        Assert.Equal("BootstrapAdmin", BootstrapAdminOptions.SectionName);
    }

    [Fact]
    public void UserPermissionScope_CompanyAdministratorShape_IsRepresentable()
    {
        var createdUtc = DateTimeOffset.UtcNow;

        var scope = new UserPermissionScope
        {
            AccountId = 42,
            UserId = "user-123",
            ScopeType = PermissionScopeType.Company,
            ScopeCompanyId = 1001,
            ScopeClientUserId = null,
            IsAdministrator = true,
            CanRead = true,
            CanWrite = true,
            CanDelete = true,
            CreatedUtc = createdUtc
        };

        Assert.Equal(42, scope.AccountId);
        Assert.Equal("user-123", scope.UserId);
        Assert.Equal(PermissionScopeType.Company, scope.ScopeType);
        Assert.Equal(1001, scope.ScopeCompanyId);
        Assert.Null(scope.ScopeClientUserId);
        Assert.True(scope.IsAdministrator);
        Assert.True(scope.CanRead);
        Assert.True(scope.CanWrite);
        Assert.True(scope.CanDelete);
        Assert.Equal(createdUtc, scope.CreatedUtc);
    }

    [Fact]
    public void UserPermissionScope_ClientScopeShape_IsRepresentable()
    {
        var createdUtc = DateTimeOffset.UtcNow;

        var scope = new UserPermissionScope
        {
            AccountId = 84,
            UserId = "manager-456",
            ScopeType = PermissionScopeType.Client,
            ScopeCompanyId = null,
            ScopeClientUserId = "client-789",
            IsAdministrator = false,
            CanRead = true,
            CanWrite = true,
            CanDelete = false,
            CreatedUtc = createdUtc
        };

        Assert.Equal(84, scope.AccountId);
        Assert.Equal("manager-456", scope.UserId);
        Assert.Equal(PermissionScopeType.Client, scope.ScopeType);
        Assert.Null(scope.ScopeCompanyId);
        Assert.Equal("client-789", scope.ScopeClientUserId);
        Assert.False(scope.IsAdministrator);
        Assert.True(scope.CanRead);
        Assert.True(scope.CanWrite);
        Assert.False(scope.CanDelete);
        Assert.Equal(createdUtc, scope.CreatedUtc);
    }
}
