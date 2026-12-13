using Microsoft.EntityFrameworkCore;
using ReceiptFish.Web.Application.Companies;
using ReceiptFish.Web.Application.Onboarding;
using ReceiptFish.Web.Application.Reports;
using ReceiptFish.Web.Application.SearchEdit;
using ReceiptFish.Web.Application.Uploads;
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
                IsAdministrator = true,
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
                IsAdministrator = true,
                CanRead = true,
                CanWrite = true,
                CanDelete = false,
                CreatedUtc = now
            });

            await context.SaveChangesAsync();

            var service = new UsersService(context);
            var accessibleCompanies = await service.GetAccessibleCompaniesAsync(account.AccountId, actor.Id);
            Assert.Equal(2, accessibleCompanies.Count);
            Assert.All(accessibleCompanies, company => Assert.True(company.CanManageUsers));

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
    public async Task SearchEdit_FinalizeEditedImage_PersistsRevisionAndRemainsIdempotent_OnSqlServerProvider()
    {
        var databaseName = $"ReceiptFishSearchEditWorkflow_{Guid.NewGuid():N}";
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
                Name = "SearchEdit Workflow Account",
                FirmName = "SearchEdit Workflow Firm",
                SubscriptionStatus = "Active",
                CreatedUtc = now,
                UpdatedUtc = now
            };

            context.Accounts.Add(account);
            await context.SaveChangesAsync();

            var company = new Company
            {
                AccountId = account.AccountId,
                Name = "SearchEdit Company",
                IsActive = true,
                CreatedUtc = now,
                UpdatedUtc = now
            };

            context.Companies.Add(company);
            await context.SaveChangesAsync();

            var actor = new ApplicationUser
            {
                AccountId = account.AccountId,
                RoleType = RoleType.Accountant,
                DisplayName = "SearchEdit Actor",
                Email = "search.actor@receiptfish.local",
                UserName = "search.actor@receiptfish.local",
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
                ScopeCompanyId = company.CompanyId,
                ScopeClientUserId = null,
                IsAdministrator = false,
                CanRead = true,
                CanWrite = true,
                CanDelete = false,
                CreatedUtc = now
            });

            await context.SaveChangesAsync();

            var image = new Image
            {
                AccountId = account.AccountId,
                CompanyId = company.CompanyId,
                UploadedByUserId = actor.Id,
                SourceType = ImageSourceType.WebUpload,
                FileName = "original.png",
                ContentType = "image/png",
                FileSizeBytes = 1024,
                StorageProvider = "Local",
                ObjectKey = "accounts/1/original.png",
                BucketName = "receipt-fish-local",
                InputText = "Original",
                MetadataJson = "{}",
                UploadedUtc = now,
                CreatedUtc = now,
                UpdatedUtc = now
            };

            context.Images.Add(image);
            await context.SaveChangesAsync();

            var service = new SearchEditService(context, new IntegrationFakeFileStorageService());

            var intent = await service.CreateEditedImageIntentAsync(new CreateEditedImageIntentRequest(
                account.AccountId,
                image.ImageId,
                actor.Id,
                "edited.png",
                "image/png",
                1024,
                "integration edit"));

            var first = await service.FinalizeEditedImageAsync(new FinalizeEditedImageRequest(
                account.AccountId,
                image.ImageId,
                actor.Id,
                "edited.png",
                "image/png",
                1024,
                intent.ObjectKey,
                "integration edit"));

            var second = await service.FinalizeEditedImageAsync(new FinalizeEditedImageRequest(
                account.AccountId,
                image.ImageId,
                actor.Id,
                "edited.png",
                "image/png",
                1024,
                intent.ObjectKey,
                "integration edit replay"));

            Assert.NotNull(first);
            Assert.NotNull(second);

            var persistedImage = await context.Images.SingleAsync(x => x.ImageId == image.ImageId);
            Assert.Equal(ImageSourceType.Edited, persistedImage.SourceType);
            Assert.Equal(intent.ObjectKey, persistedImage.ObjectKey);

            var revisions = await context.ImageRevisions.Where(x => x.ImageId == image.ImageId).ToListAsync();
            Assert.Single(revisions);
            Assert.Equal("accounts/1/original.png", revisions[0].PreviousObjectKey);
            Assert.Equal(intent.ObjectKey, revisions[0].NewObjectKey);
        }
        finally
        {
            await using var cleanupContext = CreateContext(connectionString);
            await cleanupContext.Database.EnsureDeletedAsync();
        }
    }

    [Fact]
    public async Task Reports_GetSummary_ReturnsScopedActivityAndMonthlyPoints_OnSqlServerProvider()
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
                Name = "Reports Workflow Account",
                FirmName = "Reports Workflow Firm",
                SubscriptionStatus = "Active",
                CreatedUtc = now,
                UpdatedUtc = now
            };
            context.Accounts.Add(account);
            await context.SaveChangesAsync();

            var company = new Company
            {
                AccountId = account.AccountId,
                Name = "Reports Workflow Company",
                IsActive = true,
                CreatedUtc = now,
                UpdatedUtc = now
            };
            context.Companies.Add(company);
            await context.SaveChangesAsync();

            var actor = new ApplicationUser
            {
                AccountId = account.AccountId,
                RoleType = RoleType.Accountant,
                DisplayName = "Reports Workflow Accountant",
                Email = "reports.workflow@receiptfish.local",
                UserName = "reports.workflow@receiptfish.local",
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
                ScopeCompanyId = company.CompanyId,
                CanRead = true,
                CanWrite = false,
                CanDelete = false,
                CreatedUtc = now
            });
            context.Images.Add(new Image
            {
                AccountId = account.AccountId,
                CompanyId = company.CompanyId,
                UploadedByUserId = actor.Id,
                SourceType = ImageSourceType.WebUpload,
                FileName = "reports-workflow.pdf",
                ContentType = "application/pdf",
                FileSizeBytes = 1024,
                StorageProvider = "Local",
                ObjectKey = "reports/workflow.pdf",
                BucketName = "receipt-fish-local",
                InputText = string.Empty,
                MetadataJson = "{}",
                UploadedUtc = now,
                CreatedUtc = now,
                UpdatedUtc = now
            });
            context.UploadPointsMonthlies.Add(new UploadPointsMonthly
            {
                AccountId = account.AccountId,
                YearMonth = $"{now.Year:D4}-{now.Month:D2}",
                PointsTotal = 5,
                CreatedUtc = now,
                UpdatedUtc = now
            });
            await context.SaveChangesAsync();

            var service = new ReportsService(context);
            var report = await service.GetSummaryAsync(new ReportsRequest(
                account.AccountId,
                actor.Id,
                now.AddDays(-1),
                now.AddDays(1)));

            Assert.Equal(1, report.TotalUploads);
            Assert.Equal(1024, report.TotalBytes);
            Assert.Equal(company.Name, Assert.Single(report.Companies).CompanyName);
            Assert.Equal(actor.DisplayName, Assert.Single(report.Users).DisplayName);
            Assert.Equal(5, Assert.Single(report.MonthlyUploadPoints).PointsTotal);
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

    private sealed class IntegrationFakeFileStorageService : IFileStorageService
    {
        public Task<CreateUploadUrlResult> CreateUploadUrlAsync(
            long accountId,
            long companyId,
            string fileName,
            string contentType,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(new CreateUploadUrlResult(
                "Local",
                "receipt-fish-local",
                $"accounts/{accountId}/companies/{companyId}/edited-{Guid.NewGuid():N}-{fileName}",
                "https://upload.local/test",
                DateTimeOffset.UtcNow.AddMinutes(15)));
        }
    }

    private static string BuildLocalDbConnectionString(string databaseName)
    {
        return $"Server=(localdb)\\mssqllocaldb;Database={databaseName};Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True";
    }
}
