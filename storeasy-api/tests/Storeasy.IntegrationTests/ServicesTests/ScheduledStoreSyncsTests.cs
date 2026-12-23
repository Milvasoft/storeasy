using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Storeasy.Application.Dtos.EventDtos;
using Storeasy.Application.Dtos.StoreJobDtos;
using Storeasy.Domain.Enums;
using Storeasy.Domain.Stores;
using Storeasy.Infrastructure.Events;
using Storeasy.IntegrationTests.TestBase;
using System.Text.Json;

namespace Storeasy.IntegrationTests.ServicesTests;

[Collection(nameof(StoreasyApiCollection))]
[Trait("Service Integration Tests", "Scheduled store syncs: app syncs and Play release state syncs, one queued job per connection.")]
public class ScheduledStoreSyncsTests(StoreasyApiFactory factory) : IntegrationTestBase(factory)
{
    /// <summary>
    /// Runs one schedule and returns the jobs it queued for the organization. The schedules cover every organization of the
    /// shared test database, so what they queued for the others is cancelled again.
    /// </summary>
    private async Task<List<StoreJob>> RunAsync(int organizationId, StoreJobKind kind, Func<ScheduledStoreSyncs, Task<int>> run)
    {
        var before = await _factory.DbAsync(db => db.StoreJobs.MaxAsync(j => (long?)j.Id)) ?? 0;

        await _factory.WithServiceAsync(run);
        await _factory.DbAsync(db => db.StoreJobs.Where(j => j.Id > before && j.OrganizationId != organizationId && j.Kind == kind && j.Status == StoreJobStatus.Queued)
                                                 .ExecuteUpdateAsync(u => u.SetProperty(j => j.Status, StoreJobStatus.Cancelled)));

        return await _factory.DbAsync(db => db.StoreJobs.AsNoTracking().Where(j => j.Id > before && j.OrganizationId == organizationId && j.Kind == kind).ToListAsync());
    }

    /// <summary>
    /// An organization with verified connections whose own first syncs are over.
    /// </summary>
    private async Task<EventOrg> QuietOrgAsync()
    {
        var org = await _factory.NewOrgAsync();

        foreach (var id in await _factory.DbAsync(db => db.StoreJobs.Where(j => j.OrganizationId == org.OrganizationId).Select(j => j.Id).ToListAsync()))
        {
            await _factory.WaitForJobAsync(id);
        }

        await _factory.DbAsync(db => db.StoreConnections.Where(c => c.OrganizationId == org.OrganizationId).ExecuteUpdateAsync(u => u.SetProperty(c => c.Status, ConnectionStatus.Verified)));

        return org;
    }

    /// <summary>
    /// A queued job that is not due for an hour, so the worker leaves it alone.
    /// </summary>
    private Task AddWaitingJobAsync(int organizationId, StoreJobKind kind, object payload)
        => _factory.DbAsync(async db =>
        {
            db.StoreJobs.Add(new StoreJob { OrganizationId = organizationId, Kind = kind, Status = StoreJobStatus.Queued, Payload = JsonSerializer.Serialize(payload), NextAttemptDate = DateTime.UtcNow.AddHours(1), MaxAttempts = 1, CreationDate = DateTime.UtcNow });
            await db.SaveChangesAsync();
        });

    [Fact]
    public async Task AppSyncs_ShouldSkipAConnectionThatAlreadyWaits()
    {
        // Arrange
        var org = await QuietOrgAsync();
        await AddWaitingJobAsync(org.OrganizationId, StoreJobKind.SyncApps, new SyncAppsPayload(org.AppleConnectionId));

        // Act
        var queued = await RunAsync(org.OrganizationId, StoreJobKind.SyncApps, s => s.QueueAppSyncsAsync(CancellationToken.None));

        // Assert
        queued.Should().ContainSingle().Which.Store.Should().Be(StoreKind.Google);
    }

    [Fact]
    public async Task AppSyncs_ShouldLeaveGooglePlayAloneWhileAPackageIsDelivered()
    {
        // Arrange
        var org = await QuietOrgAsync();
        await AddWaitingJobAsync(org.OrganizationId, StoreJobKind.ProcessArtifact, new ProcessArtifactPayload(0, 1));

        // Act
        var queued = await RunAsync(org.OrganizationId, StoreJobKind.SyncApps, s => s.QueueAppSyncsAsync(CancellationToken.None));

        // Assert
        queued.Should().ContainSingle().Which.Store.Should().Be(StoreKind.Apple);
    }

    [Fact]
    public async Task PlayReleaseSyncs_ShouldQueueTheGoogleConnection()
    {
        // Arrange
        var org = await QuietOrgAsync();

        // Act
        var queued = await RunAsync(org.OrganizationId, StoreJobKind.SyncVersionStates, s => s.QueuePlayReleaseSyncsAsync(CancellationToken.None));

        // Assert
        queued.Should().ContainSingle().Which.Store.Should().Be(StoreKind.Google);
        JsonSerializer.Deserialize<SyncVersionStatesPayload>(queued[0].Payload).Should().Be(new SyncVersionStatesPayload(org.GoogleConnectionId));
    }
}
