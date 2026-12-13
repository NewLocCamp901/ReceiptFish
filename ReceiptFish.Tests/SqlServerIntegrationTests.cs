using Microsoft.EntityFrameworkCore;
using ReceiptFish.Web.Application.Companies;
using ReceiptFish.Web.Application.IntakeStatus;
using ReceiptFish.Web.Application.Onboarding;
using ReceiptFish.Web.Application.Reports;
using ReceiptFish.Web.Application.Users;
using ReceiptFish.Web.Infrastructure.Identity;
using ReceiptFish.Web.Infrastructure.Persistence;
using ReceiptFish.Web.Infrastructure.Persistence.Entities;
using ReceiptFish.Web.Infrastructure.Persistence.Enums;
using Xunit;

namespace ReceiptFish.Tests;

public sealed class SqlServerIntegrationTests
{
    [Fact]
    public async Task UserPermissionScope_InvalidCompanyShape_ViolatesCheckConstraint()
    {
        var databaseName = $"ReceiptFishConstraint_{Guid.NewGuid():N}";
        var connectionString = BuildLocalDbConnectionString(databaseName);

        try
        {
            await using (var setupContext = CreateContext(connectionString))
            {
                await setupContext.Database.MigrateAsync();
            }

            await using var context = CreateContext(connectionString);

            var now = DateTimeOffset.UtcNow;
            var account = new Account
            {
                Name = "Constraint Account",
                FirmName = "Constraint Firm",
                SubscriptionStatus = "Active",
                CreatedUtc = now,
                UpdatedUtc = now
            };

            context.Accounts.Add(account);
            await context.SaveChangesAsync();

            var user = new ApplicationUser
            {
                Id = Guid.NewGuid().ToString(),
                AccountId = account.AccountId,
                RoleType = RoleType.Accountant,
                DisplayName = "Constraint User",
                IsActive = true,
                UserName = "constraint.user@receiptfish.local",
                Email = "constraint.user@receiptfish.local",
                CreatedUtc = now,
                UpdatedUtc = now
            };

            context.Users.Add(user);
            await context.SaveChangesAsync();

            context.UserPermissionScopes.Add(new UserPermissionScope
            {
                AccountId = account.AccountId,
                UserId = user.Id,
                ScopeType = PermissionScopeType.Company,
                ScopeCompanyId = null,
                ScopeClientUserId = null,
                IsAdministrator = true,
                CanRead = true,
                CanWrite = true,
                CanDelete = true,
                CreatedUtc = now
            });

            await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
        }
        finally
        {
            await using var cleanupContext = CreateContext(connectionString);
            await cleanupContext.Database.EnsureDeletedAsync();
        }
    }

    [Fact]
    public async Task Companies_DuplicateNameWithinSameAccount_ViolatesUniqueIndex()
    {
        var databaseName = $"ReceiptFishUnique_{Guid.NewGuid():N}";
        var connectionString = BuildLocalDbConnectionString(databaseName);

        try
        {
            await using (var setupContext = CreateContext(connectionString))
            {
                await setupContext.Database.MigrateAsync();
            }

            await using var context = CreateContext(connectionString);

            var now = DateTimeOffset.UtcNow;
            var account = new Account
            {
                Name = "Unique Account",
                FirmName = "Unique Firm",
                SubscriptionStatus = "Active",
                CreatedUtc = now,
                UpdatedUtc = now
            };

            context.Accounts.Add(account);
            await context.SaveChangesAsync();

            context.Companies.Add(new Company
            {
                AccountId = account.AccountId,
                Name = "Contoso",
                IsActive = true,
                CreatedUtc = now,
                UpdatedUtc = now
            });

            await context.SaveChangesAsync();

            context.Companies.Add(new Company
            {
                AccountId = account.AccountId,
                Name = "Contoso",
                IsActive = true,
                CreatedUtc = now,
                UpdatedUtc = now
            });

            await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
        }
        finally
        {
            await using var cleanupContext = CreateContext(connectionString);
            await cleanupContext.Database.EnsureDeletedAsync();
        }
    }

    [Fact]
    public async Task RegistrationDraft_CanBePersisted_WithExpectedStatus()
    {
        var databaseName = $"ReceiptFishRegDraft_{Guid.NewGuid():N}";
        var connectionString = BuildLocalDbConnectionString(databaseName);

        try
        {
            await using (var setupContext = CreateContext(connectionString))
            {
                await setupContext.Database.MigrateAsync();
            }

            await using var context = CreateContext(connectionString);
            var now = DateTimeOffset.UtcNow;

            var draft = new RegistrationDraft
            {
                Email = "registrant@receiptfish.local",
                RegistrantName = "Receipt Registrant",
                FirmName = "Receipt Firm",
                PhoneNumber = "555-0101",
                BillingAddressJson = "{\"line1\":\"123 Main\",\"city\":\"Seattle\"}",
                SelectedSubscriptionPlaceholder = "Starter",
                Status = RegistrationDraftStatus.CheckoutPending,
                CreatedUtc = now,
                UpdatedUtc = now
            };

            context.RegistrationDrafts.Add(draft);
            await context.SaveChangesAsync();

            var persisted = await context.RegistrationDrafts.SingleAsync(x => x.RegistrationDraftId == draft.RegistrationDraftId);

            Assert.Equal("registrant@receiptfish.local", persisted.Email);
            Assert.Equal(RegistrationDraftStatus.CheckoutPending, persisted.Status);
            Assert.Equal("Receipt Firm", persisted.FirmName);
        }
        finally
        {
            await using var cleanupContext = CreateContext(connectionString);
            await cleanupContext.Database.EnsureDeletedAsync();
        }
    }

    [Fact]
    public async Task SubscriptionCheckoutAttempt_RequiresValidRegistrationDraftForeignKey()
    {
        var databaseName = $"ReceiptFishCheckoutFk_{Guid.NewGuid():N}";
        var connectionString = BuildLocalDbConnectionString(databaseName);

        try
        {
            await using (var setupContext = CreateContext(connectionString))
            {
                await setupContext.Database.MigrateAsync();
            }

            await using var context = CreateContext(connectionString);
            var now = DateTimeOffset.UtcNow;

            context.SubscriptionCheckoutAttempts.Add(new SubscriptionCheckoutAttempt
            {
                RegistrationDraftId = 987654321,
                PaymentProcessor = "Stripe",
                ProcessorSessionId = "sess_123",
                ProcessorPaymentIntentId = "pi_123",
                Amount = 29.99m,
                Currency = "USD",
                Status = SubscriptionCheckoutAttemptStatus.Initiated,
                CreatedUtc = now,
                UpdatedUtc = now
            });

            await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
        }
        finally
        {
            await using var cleanupContext = CreateContext(connectionString);
            await cleanupContext.Database.EnsureDeletedAsync();
        }
    }

    [Fact]
    public async Task OnboardingService_ReadAndCheckoutPendingWorkflow_WorksAgainstSqlServerProvider()
    {
        var databaseName = $"ReceiptFishOnboardingWorkflow_{Guid.NewGuid():N}";
        var connectionString = BuildLocalDbConnectionString(databaseName);

        try
        {
            await using (var setupContext = CreateContext(connectionString))
            {
                await setupContext.Database.MigrateAsync();
            }

            await using var context = CreateContext(connectionString);
            var service = new OnboardingService(context);

            var draftId = await service.CreateRegistrationDraftAsync(new CreateRegistrationDraftRequest(
                Email: "workflow@receiptfish.local",
                RegistrantName: "Workflow Registrant",
                FirmName: "Workflow Firm",
                PhoneNumber: "555-0101",
                BillingAddressJson: "{}",
                SelectedSubscriptionPlaceholder: "Starter",
                Status: RegistrationDraftStatus.Draft));

            await service.CreateSubscriptionCheckoutAttemptAsync(new CreateSubscriptionCheckoutAttemptRequest(
                RegistrationDraftId: draftId,
                PaymentProcessor: "Stripe",
                ProcessorSessionId: "sess_workflow_1",
                ProcessorPaymentIntentId: "pi_workflow_1",
                Amount: 29.99m,
                Currency: "USD",
                Status: SubscriptionCheckoutAttemptStatus.Initiated,
                FailureReason: null));

            await service.CreateSubscriptionCheckoutAttemptAsync(new CreateSubscriptionCheckoutAttemptRequest(
                RegistrationDraftId: draftId,
                PaymentProcessor: "Stripe",
                ProcessorSessionId: "sess_workflow_2",
                ProcessorPaymentIntentId: "pi_workflow_2",
                Amount: 29.99m,
                Currency: "USD",
                Status: SubscriptionCheckoutAttemptStatus.Succeeded,
                FailureReason: null));

            var draft = await service.GetRegistrationDraftAsync(draftId);
            var attempts = await service.GetSubscriptionCheckoutAttemptsAsync(draftId);
            var updated = await service.MarkRegistrationDraftCheckoutPendingAsync(draftId);
            var updatedDraft = await service.GetRegistrationDraftAsync(draftId);

            Assert.NotNull(draft);
            Assert.Equal(2, attempts.Count);
            Assert.True(updated);
            Assert.NotNull(updatedDraft);
            Assert.Equal(RegistrationDraftStatus.CheckoutPending, updatedDraft!.Status);
        }
        finally
        {
            await using var cleanupContext = CreateContext(connectionString);
            await cleanupContext.Database.EnsureDeletedAsync();
        }
    }

    [Fact]
    public async Task OnboardingService_PaymentResultProvisioning_IsIdempotentAgainstSqlServerProvider()
    {
        var databaseName = $"ReceiptFishOnboardingProvisioning_{Guid.NewGuid():N}";
        var connectionString = BuildLocalDbConnectionString(databaseName);

        try
        {
            await using (var setupContext = CreateContext(connectionString))
            {
                await setupContext.Database.MigrateAsync();
            }

            await using var context = CreateContext(connectionString);
            var service = new OnboardingService(context);

            var now = DateTimeOffset.UtcNow;
            var actorAccount = new Account
            {
                Name = "Provisioning Registrant",
                FirmName = "Provisioning Firm",
                SubscriptionStatus = "Active",
                CreatedUtc = now,
                UpdatedUtc = now
            };
            context.Accounts.Add(actorAccount);
            await context.SaveChangesAsync();

            var actor = new ApplicationUser
            {
                AccountId = actorAccount.AccountId,
                RoleType = RoleType.Accountant,
                DisplayName = "Provisioning Actor",
                Email = "actor-provisioning@receiptfish.local",
                UserName = "actor-provisioning@receiptfish.local",
                NormalizedEmail = "ACTOR-PROVISIONING@RECEIPTFISH.LOCAL",
                NormalizedUserName = "ACTOR-PROVISIONING@RECEIPTFISH.LOCAL",
                IsActive = true,
                CreatedUtc = now,
                UpdatedUtc = now
            };
            context.Users.Add(actor);
            await context.SaveChangesAsync();

            var draftId = await service.CreateRegistrationDraftAsync(new CreateRegistrationDraftRequest(
                Email: "provisioning@receiptfish.local",
                RegistrantName: "Provisioning Registrant",
                FirmName: "Provisioning Firm",
                PhoneNumber: "555-0101",
                BillingAddressJson: "{}",
                SelectedSubscriptionPlaceholder: "Starter",
                Status: RegistrationDraftStatus.CheckoutPending));

            var attemptId = await service.CreateSubscriptionCheckoutAttemptAsync(new CreateSubscriptionCheckoutAttemptRequest(
                RegistrationDraftId: draftId,
                PaymentProcessor: "Stripe",
                ProcessorSessionId: "sess_provisioning",
                ProcessorPaymentIntentId: "pi_provisioning",
                Amount: 39.99m,
                Currency: "USD",
                Status: SubscriptionCheckoutAttemptStatus.Initiated,
                FailureReason: null));

            var first = await service.ProcessCheckoutPaymentResultAsync(new ProcessCheckoutPaymentResultRequest(
                attemptId,
                actor.Id,
                SubscriptionCheckoutAttemptStatus.Succeeded,
                null));

            var second = await service.ProcessCheckoutPaymentResultAsync(new ProcessCheckoutPaymentResultRequest(
                attemptId,
                actor.Id,
                SubscriptionCheckoutAttemptStatus.Succeeded,
                null));

            Assert.NotNull(first.AccountId);
            Assert.NotNull(first.AdminUserId);
            Assert.NotNull(first.CompanyId);
            Assert.Equal(first.AccountId, second.AccountId);
            Assert.Equal(first.AdminUserId, second.AdminUserId);
            Assert.Equal(first.CompanyId, second.CompanyId);
            Assert.True(second.IsIdempotentReplay);

            var accountCount = await context.Accounts.CountAsync();
            Assert.InRange(accountCount, 1, 2);
            var userCount = await context.Users.CountAsync(x => x.AccountId == first.AccountId);
            Assert.InRange(userCount, 1, 2);
            Assert.Equal(1, await context.Companies.CountAsync(x => x.AccountId == first.AccountId));
        }
        finally
        {
            await using var cleanupContext = CreateContext(connectionString);
            await cleanupContext.Database.EnsureDeletedAsync();
        }
    }

    [Fact]
    public async Task OnboardingService_PaymentResultProvisioning_ThrowsUnauthorized_ForCrossTenantAccountBoundary()
    {
        var databaseName = $"ReceiptFishOnboardingProvisioningCrossTenant_{Guid.NewGuid():N}";
        var connectionString = BuildLocalDbConnectionString(databaseName);

        try
        {
            await using (var setupContext = CreateContext(connectionString))
            {
                await setupContext.Database.MigrateAsync();
            }

            await using var context = CreateContext(connectionString);
            var service = new OnboardingService(context);
            var now = DateTimeOffset.UtcNow;

            var existingProvisionedAccount = new Account
            {
                Name = "Provisioned Registrant",
                FirmName = "Provisioned Firm",
                SubscriptionStatus = "Active",
                CreatedUtc = now,
                UpdatedUtc = now
            };
            context.Accounts.Add(existingProvisionedAccount);

            var actorAccount = new Account
            {
                Name = "Different Tenant Account",
                FirmName = "Different Tenant Firm",
                SubscriptionStatus = "Active",
                CreatedUtc = now,
                UpdatedUtc = now
            };
            context.Accounts.Add(actorAccount);
            await context.SaveChangesAsync();

            var actor = new ApplicationUser
            {
                AccountId = actorAccount.AccountId,
                RoleType = RoleType.Accountant,
                DisplayName = "Cross Tenant Actor",
                Email = "provisioned@receiptfish.local",
                UserName = "provisioned@receiptfish.local",
                NormalizedEmail = "PROVISIONED@RECEIPTFISH.LOCAL",
                NormalizedUserName = "PROVISIONED@RECEIPTFISH.LOCAL",
                IsActive = true,
                CreatedUtc = now,
                UpdatedUtc = now
            };
            context.Users.Add(actor);
            await context.SaveChangesAsync();

            var draftId = await service.CreateRegistrationDraftAsync(new CreateRegistrationDraftRequest(
                Email: "provisioned@receiptfish.local",
                RegistrantName: "Provisioned Registrant",
                FirmName: "Provisioned Firm",
                PhoneNumber: "555-0101",
                BillingAddressJson: "{}",
                SelectedSubscriptionPlaceholder: "Starter",
                Status: RegistrationDraftStatus.CheckoutPending));

            var attemptId = await service.CreateSubscriptionCheckoutAttemptAsync(new CreateSubscriptionCheckoutAttemptRequest(
                RegistrationDraftId: draftId,
                PaymentProcessor: "Stripe",
                ProcessorSessionId: "sess_cross_tenant",
                ProcessorPaymentIntentId: "pi_cross_tenant",
                Amount: 39.99m,
                Currency: "USD",
                Status: SubscriptionCheckoutAttemptStatus.Initiated,
                FailureReason: null));

            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.ProcessCheckoutPaymentResultAsync(new ProcessCheckoutPaymentResultRequest(
                attemptId,
                actor.Id,
                SubscriptionCheckoutAttemptStatus.Succeeded,
                null)));
        }
        finally
        {
            await using var cleanupContext = CreateContext(connectionString);
            await cleanupContext.Database.EnsureDeletedAsync();
        }
    }

    [Fact]
    public async Task CompaniesService_ListCreateUpdateWorkflow_WorksAgainstSqlServerProvider()
    {
        var databaseName = $"ReceiptFishCompaniesWorkflow_{Guid.NewGuid():N}";
        var connectionString = BuildLocalDbConnectionString(databaseName);

        try
        {
            await using (var setupContext = CreateContext(connectionString))
            {
                await setupContext.Database.MigrateAsync();
            }

            await using var context = CreateContext(connectionString);
            var now = DateTimeOffset.UtcNow;
            var account = new Account
            {
                Name = "Companies Workflow Account",
                FirmName = "Companies Workflow Firm",
                SubscriptionStatus = "Active",
                CreatedUtc = now,
                UpdatedUtc = now
            };

            context.Accounts.Add(account);
            await context.SaveChangesAsync();

            var anchorCompany = new Company
            {
                AccountId = account.AccountId,
                Name = "Anchor Company",
                IsActive = true,
                CreatedUtc = now,
                UpdatedUtc = now
            };

            context.Companies.Add(anchorCompany);
            await context.SaveChangesAsync();

            var actor = new ApplicationUser
            {
                AccountId = account.AccountId,
                RoleType = RoleType.Accountant,
                DisplayName = "Companies Workflow Accountant",
                Email = "companies.actor@receiptfish.local",
                UserName = "companies.actor@receiptfish.local",
                IsActive = true,
                CreatedUtc = now,
                UpdatedUtc = now
            };

            context.Users.Add(actor);
            await context.SaveChangesAsync();

            context.UserPermissionScopes.Add(new UserPermissionScope
            {
                AccountId = account.AccountId,
                UserId = actor.Id,
                ScopeType = PermissionScopeType.Company,
                ScopeCompanyId = anchorCompany.CompanyId,
                ScopeClientUserId = null,
                IsAdministrator = true,
                CanRead = true,
                CanWrite = true,
                CanDelete = true,
                CreatedUtc = now
            });

            await context.SaveChangesAsync();

            var service = new CompaniesService(context);

            var companyId = await service.CreateCompanyAsync(new CreateCompanyRequest(
                account.AccountId,
                actor.Id,
                "Contoso",
                "Initial notes",
                true));

            var listedCompanies = await service.GetCompaniesAsync(account.AccountId, actor.Id);
            var updated = await service.UpdateCompanyAsync(new UpdateCompanyRequest(
                companyId,
                account.AccountId,
                actor.Id,
                "Contoso Updated",
                "Updated notes",
                false));

            var persisted = await context.Companies.SingleAsync(x => x.CompanyId == companyId);

            Assert.Contains(listedCompanies, x => x.CompanyId == companyId);
            Assert.True(updated);
            Assert.Equal("Contoso Updated", persisted.Name);
            Assert.Equal("Updated notes", persisted.Notes);
            Assert.False(persisted.IsActive);
        }
        finally
        {
            await using var cleanupContext = CreateContext(connectionString);
            await cleanupContext.Database.EnsureDeletedAsync();
        }
    }

    [Fact]
    public async Task UsersService_ListCreateUpdateWorkflow_WorksAgainstSqlServerProvider()
    {
        var databaseName = $"ReceiptFishUsersWorkflow_{Guid.NewGuid():N}";
        var connectionString = BuildLocalDbConnectionString(databaseName);

        try
        {
            await using (var setupContext = CreateContext(connectionString))
            {
                await setupContext.Database.MigrateAsync();
            }

            await using var context = CreateContext(connectionString);
            var now = DateTimeOffset.UtcNow;
            var account = new Account
            {
                Name = "Users Workflow Account",
                FirmName = "Users Workflow Firm",
                SubscriptionStatus = "Active",
                CreatedUtc = now,
                UpdatedUtc = now
            };

            context.Accounts.Add(account);
            await context.SaveChangesAsync();

            var companyA = new Company
            {
                AccountId = account.AccountId,
                Name = "Company A",
                IsActive = true,
                CreatedUtc = now,
                UpdatedUtc = now
            };

            var companyB = new Company
            {
                AccountId = account.AccountId,
                Name = "Company B",
                IsActive = true,
                CreatedUtc = now,
                UpdatedUtc = now
            };

            context.Companies.Add(companyA);
            context.Companies.Add(companyB);
            await context.SaveChangesAsync();

            var actor = new ApplicationUser
            {
                AccountId = account.AccountId,
                RoleType = RoleType.Accountant,
                DisplayName = "Users Workflow Accountant",
                Email = "users.actor@receiptfish.local",
                UserName = "users.actor@receiptfish.local",
                IsActive = true,
                CreatedUtc = now,
                UpdatedUtc = now
            };

            context.Users.Add(actor);
            await context.SaveChangesAsync();

            context.UserPermissionScopes.Add(new UserPermissionScope
            {
                AccountId = account.AccountId,
                UserId = actor.Id,
                ScopeType = PermissionScopeType.Company,
                ScopeCompanyId = companyA.CompanyId,
                ScopeClientUserId = null,
                IsAdministrator = false,
                CanRead = true,
                CanWrite = true,
                CanDelete = false,
                CreatedUtc = now
            });

            context.UserPermissionScopes.Add(new UserPermissionScope
            {
                AccountId = account.AccountId,
                UserId = actor.Id,
                ScopeType = PermissionScopeType.Company,
                ScopeCompanyId = companyB.CompanyId,
                ScopeClientUserId = null,
                IsAdministrator = false,
                CanRead = true,
                CanWrite = true,
                CanDelete = false,
                CreatedUtc = now
            });

            await context.SaveChangesAsync();

            var service = new UsersService(context);

            var userId = await service.CreateClientUserAsync(new CreateClientUserRequest(
                account.AccountId,
                companyA.CompanyId,
                actor.Id,
                "client.workflow@receiptfish.local",
                "Workflow Client",
                "555-0101",
                true));

            var listedInA = await service.GetClientUsersAsync(account.AccountId, companyA.CompanyId, actor.Id);

            var updated = await service.UpdateClientUserAsync(new UpdateClientUserRequest(
                userId,
                account.AccountId,
                companyB.CompanyId,
                actor.Id,
                "client.updated@receiptfish.local",
                "Workflow Client Updated",
                "555-0102",
                false));

            var listedInB = await service.GetClientUsersAsync(account.AccountId, companyB.CompanyId, actor.Id);
            var user = await context.Users.SingleAsync(x => x.Id == userId);
            var membership = await context.ClientCompanyMemberships.SingleAsync(x => x.ClientUserId == userId);

            Assert.Single(listedInA);
            Assert.True(updated);
            Assert.Single(listedInB);
            Assert.Equal("client.updated@receiptfish.local", user.Email);
            Assert.False(user.IsActive);
            Assert.Equal(companyB.CompanyId, membership.CompanyId);
        }
        finally
        {
            await using var cleanupContext = CreateContext(connectionString);
            await cleanupContext.Database.EnsureDeletedAsync();
        }
    }

    [Fact]
    public async Task ReportsService_DateRangeAndPermissionScope_WorkAgainstSqlServerProvider()
    {
        var databaseName = $"ReceiptFishReportsWorkflow_{Guid.NewGuid():N}";
        var connectionString = BuildLocalDbConnectionString(databaseName);

        try
        {
            await using (var setupContext = CreateContext(connectionString))
            {
                await setupContext.Database.MigrateAsync();
            }

            await using var context = CreateContext(connectionString);
            var now = DateTimeOffset.UtcNow;
            var account = new Account
            {
                Name = "Reports SQL Account",
                FirmName = "Reports SQL Firm",
                SubscriptionStatus = "Active",
                CreatedUtc = now,
                UpdatedUtc = now
            };

            context.Accounts.Add(account);
            await context.SaveChangesAsync();

            var companyA = new Company
            {
                AccountId = account.AccountId,
                Name = "Readable Company",
                IsActive = true,
                CreatedUtc = now,
                UpdatedUtc = now
            };
            var companyB = new Company
            {
                AccountId = account.AccountId,
                Name = "Forbidden Company",
                IsActive = true,
                CreatedUtc = now,
                UpdatedUtc = now
            };

            context.Companies.AddRange(companyA, companyB);
            await context.SaveChangesAsync();

            var actor = new ApplicationUser
            {
                AccountId = account.AccountId,
                RoleType = RoleType.Accountant,
                DisplayName = "Reports Accountant",
                Email = "reports.sql@receiptfish.local",
                UserName = "reports.sql@receiptfish.local",
                IsActive = true,
                CreatedUtc = now,
                UpdatedUtc = now
            };

            context.Users.Add(actor);
            await context.SaveChangesAsync();

            context.UserPermissionScopes.Add(new UserPermissionScope
            {
                AccountId = account.AccountId,
                UserId = actor.Id,
                ScopeType = PermissionScopeType.Company,
                ScopeCompanyId = companyA.CompanyId,
                IsAdministrator = false,
                CanRead = true,
                CanWrite = false,
                CanDelete = false,
                CreatedUtc = now
            });

            context.Images.AddRange(
                new Image
                {
                    AccountId = account.AccountId,
                    CompanyId = companyA.CompanyId,
                    UploadedByUserId = actor.Id,
                    SourceType = ImageSourceType.WebUpload,
                    FileName = "inside.pdf",
                    ContentType = "application/pdf",
                    FileSizeBytes = 1500,
                    StorageProvider = "Local",
                    ObjectKey = "inside.pdf",
                    BucketName = "local",
                    UploadedUtc = now.AddDays(-2),
                    CreatedUtc = now,
                    UpdatedUtc = now
                },
                new Image
                {
                    AccountId = account.AccountId,
                    CompanyId = companyA.CompanyId,
                    UploadedByUserId = actor.Id,
                    SourceType = ImageSourceType.WebUpload,
                    FileName = "outside.pdf",
                    ContentType = "application/pdf",
                    FileSizeBytes = 999,
                    StorageProvider = "Local",
                    ObjectKey = "outside.pdf",
                    BucketName = "local",
                    UploadedUtc = now.AddDays(-20),
                    CreatedUtc = now,
                    UpdatedUtc = now
                },
                new Image
                {
                    AccountId = account.AccountId,
                    CompanyId = companyB.CompanyId,
                    UploadedByUserId = actor.Id,
                    SourceType = ImageSourceType.WebUpload,
                    FileName = "forbidden.pdf",
                    ContentType = "application/pdf",
                    FileSizeBytes = 500,
                    StorageProvider = "Local",
                    ObjectKey = "forbidden.pdf",
                    BucketName = "local",
                    UploadedUtc = now.AddDays(-2),
                    CreatedUtc = now,
                    UpdatedUtc = now
                });

            context.UploadPointsMonthlies.Add(new UploadPointsMonthly
            {
                AccountId = account.AccountId,
                YearMonth = now.ToString("yyyy-MM"),
                PointsTotal = 2,
                CreatedUtc = now,
                UpdatedUtc = now
            });

            await context.SaveChangesAsync();

            var service = new ReportsService(context);
            var summary = await service.GetSummaryAsync(new ReportsSummaryRequest(
                account.AccountId,
                actor.Id,
                now.AddDays(-7),
                now,
                companyA.CompanyId));

            Assert.Single(summary.CompanyActivity);
            Assert.Equal(companyA.CompanyId, summary.CompanyActivity[0].CompanyId);
            Assert.Equal(1, summary.CompanyActivity[0].ImagesUploaded);
            Assert.Single(summary.UserActivity);
            Assert.Equal(2, summary.TotalUploadPoints);

            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.GetSummaryAsync(
                new ReportsSummaryRequest(account.AccountId, actor.Id, now.AddDays(-7), now, companyB.CompanyId)));
        }
        finally
        {
            await using var cleanupContext = CreateContext(connectionString);
            await cleanupContext.Database.EnsureDeletedAsync();
        }
    }

    [Fact]
    public async Task IntakeStatus_ScopeAndCrossChannelOrdering_WorkAgainstSqlServerProvider()
    {
        var databaseName = $"ReceiptFishIntakeWorkflow_{Guid.NewGuid():N}";
        var connectionString = BuildLocalDbConnectionString(databaseName);

        try
        {
            await using (var setupContext = CreateContext(connectionString))
            {
                await setupContext.Database.MigrateAsync();
            }

            await using var context = CreateContext(connectionString);
            var now = DateTimeOffset.UtcNow;
            var account = new Account
            {
                Name = "Intake SQL Account",
                FirmName = "Intake SQL Firm",
                SubscriptionStatus = "Active",
                CreatedUtc = now,
                UpdatedUtc = now
            };

            context.Accounts.Add(account);
            await context.SaveChangesAsync();

            var companyA = new Company
            {
                AccountId = account.AccountId,
                Name = "Readable Intake Company",
                IsActive = true,
                CreatedUtc = now,
                UpdatedUtc = now
            };
            var companyB = new Company
            {
                AccountId = account.AccountId,
                Name = "Forbidden Intake Company",
                IsActive = true,
                CreatedUtc = now,
                UpdatedUtc = now
            };

            context.Companies.AddRange(companyA, companyB);
            await context.SaveChangesAsync();

            var actor = new ApplicationUser
            {
                AccountId = account.AccountId,
                RoleType = RoleType.Accountant,
                DisplayName = "Intake Accountant",
                Email = "intake.sql@receiptfish.local",
                UserName = "intake.sql@receiptfish.local",
                IsActive = true,
                CreatedUtc = now,
                UpdatedUtc = now
            };

            context.Users.Add(actor);
            await context.SaveChangesAsync();

            context.UserPermissionScopes.Add(new UserPermissionScope
            {
                AccountId = account.AccountId,
                UserId = actor.Id,
                ScopeType = PermissionScopeType.Company,
                ScopeCompanyId = companyA.CompanyId,
                IsAdministrator = false,
                CanRead = true,
                CanWrite = false,
                CanDelete = false,
                CreatedUtc = now
            });

            context.InboundEmailMessages.Add(new InboundEmailMessage
            {
                AccountId = account.AccountId,
                ResolvedCompanyId = companyA.CompanyId,
                SenderEmail = "new@receiptfish.local",
                Subject = "Newest email",
                BodyText = "Email body",
                ProcessingStatus = "Processed",
                ReceivedUtc = now.AddMinutes(-5),
                ProcessedUtc = now.AddMinutes(-4)
            });

            context.InboundSmsMessages.AddRange(
                new InboundSmsMessage
                {
                    AccountId = account.AccountId,
                    ResolvedCompanyId = companyA.CompanyId,
                    SenderPhoneNumber = "+15550001111",
                    MessageBody = "Older SMS",
                    MediaCount = 1,
                    ProcessingStatus = "Processed",
                    ReceivedUtc = now.AddMinutes(-20),
                    ProcessedUtc = now.AddMinutes(-19)
                },
                new InboundSmsMessage
                {
                    AccountId = account.AccountId,
                    ResolvedCompanyId = companyB.CompanyId,
                    SenderPhoneNumber = "+15550002222",
                    MessageBody = "Forbidden SMS",
                    MediaCount = 1,
                    ProcessingStatus = "Processed",
                    ReceivedUtc = now,
                    ProcessedUtc = now
                });

            await context.SaveChangesAsync();

            var service = new IntakeStatusService(context);
            var feed = await service.GetFeedAsync(new IntakeStatusFeedRequest(
                account.AccountId,
                actor.Id,
                companyA.CompanyId,
                50));

            Assert.Equal(2, feed.Count);
            Assert.Equal("Email", feed[0].Channel);
            Assert.Equal("Sms", feed[1].Channel);
            Assert.All(feed, item => Assert.Equal(companyA.CompanyId, item.CompanyId));

            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.GetFeedAsync(
                new IntakeStatusFeedRequest(account.AccountId, actor.Id, companyB.CompanyId, 50)));
        }
        finally
        {
            await using var cleanupContext = CreateContext(connectionString);
            await cleanupContext.Database.EnsureDeletedAsync();
        }
    }

    private static AppDbContext CreateContext(string connectionString)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer(connectionString)
            .Options;

        return new AppDbContext(options);
    }

    private static string BuildLocalDbConnectionString(string databaseName)
    {
        return $"Server=(localdb)\\mssqllocaldb;Database={databaseName};Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True";
    }
}
