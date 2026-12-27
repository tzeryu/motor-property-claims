using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Claims.IntegrationTests.Infrastructure;
using Xunit;

namespace Claims.IntegrationTests.Incidents;

public sealed class IncidentManagementTests
{
    [Fact]
    public async Task Claimant_CanLinkMotorAndPropertyClaimsToOneIncident()
    {
        using var factory = new ClaimsApiFactory();
        try
        {
            await factory.InitializeDatabaseAsync();
            using var client = factory.CreateAuthenticatedClient("Claimant");

            var motorResponse = await client.PostAsJsonAsync("/api/v1/claims", CreateMotorClaimRequest());
            Assert.Equal(HttpStatusCode.Created, motorResponse.StatusCode);
            var motorId = await ReadIdAsync(motorResponse);

            var propertyResponse = await client.PostAsJsonAsync("/api/v1/claims", CreatePropertyClaimRequest());
            Assert.Equal(HttpStatusCode.Created, propertyResponse.StatusCode);
            var propertyId = await ReadIdAsync(propertyResponse);

            var incidentResponse = await client.PostAsJsonAsync("/api/v1/incidents", new
            {
                incidentDate = "2026-11-20",
                location = "Kuala Lumpur",
                description = "A severe storm damaged the insured house and the vehicle parked outside."
            });
            Assert.Equal(HttpStatusCode.Created, incidentResponse.StatusCode);
            var incidentId = await ReadIdAsync(incidentResponse);

            var linkMotor = await client.PostAsync($"/api/v1/incidents/{incidentId}/claims/{motorId}", null);
            var linkProperty = await client.PostAsync($"/api/v1/incidents/{incidentId}/claims/{propertyId}", null);
            Assert.Equal(HttpStatusCode.NoContent, linkMotor.StatusCode);
            Assert.Equal(HttpStatusCode.NoContent, linkProperty.StatusCode);

            var getResponse = await client.GetAsync($"/api/v1/incidents/{incidentId}");
            Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);

            using var document = JsonDocument.Parse(await getResponse.Content.ReadAsStringAsync());
            var root = document.RootElement;
            Assert.Equal(incidentId, root.GetProperty("id").GetGuid());

            var linkedClaims = root.GetProperty("claims");
            Assert.Equal(2, linkedClaims.GetArrayLength());
            Assert.Contains(linkedClaims.EnumerateArray(), claim => claim.GetProperty("claimType").GetString() == "Motor");
            Assert.Contains(linkedClaims.EnumerateArray(), claim => claim.GetProperty("claimType").GetString() == "Property");

            // Both claims remain separately addressable through the original claims API.
            var motorDetails = await client.GetAsync($"/api/v1/claims/{motorId}");
            var propertyDetails = await client.GetAsync($"/api/v1/claims/{propertyId}");
            Assert.Equal(HttpStatusCode.OK, motorDetails.StatusCode);
            Assert.Equal(HttpStatusCode.OK, propertyDetails.StatusCode);
        }
        finally
        {
            await factory.DeleteDatabaseAsync();
        }
    }

    [Fact]
    public async Task DifferentClaimant_CannotReadOrLinkAnotherUsersIncident()
    {
        using var factory = new ClaimsApiFactory();
        try
        {
            await factory.InitializeDatabaseAsync();
            using var ownerClient = factory.CreateAuthenticatedClient("Claimant");
            using var otherClient = factory.CreateAuthenticatedClient(
                ClaimsApiFactory.TestOtherClaimantUserId,
                "Claimant");

            var response = await ownerClient.PostAsJsonAsync("/api/v1/incidents", new
            {
                incidentDate = "2026-11-20",
                location = "Kuala Lumpur",
                description = "Storm damage."
            });
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
            var incidentId = await ReadIdAsync(response);

            var getResponse = await otherClient.GetAsync($"/api/v1/incidents/{incidentId}");
            Assert.Equal(HttpStatusCode.NotFound, getResponse.StatusCode);

            var linkResponse = await otherClient.PostAsync(
                $"/api/v1/incidents/{incidentId}/claims/{Guid.NewGuid()}",
                null);
            Assert.Equal(HttpStatusCode.NotFound, linkResponse.StatusCode);
        }
        finally
        {
            await factory.DeleteDatabaseAsync();
        }
    }

    private static async Task<Guid> ReadIdAsync(HttpResponseMessage response)
    {
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return document.RootElement.GetProperty("id").GetGuid();
    }

    private static object CreateMotorClaimRequest() => new
    {
        claimType = "motor",
        claimantName = "John Tan",
        claimantEmail = "john@example.com",
        claimantPhone = "0123456789",
        policyDetails = new
        {
            policyNumber = "MOT-2026-001",
            policyholderName = "John Tan",
            coverageStartDate = "2026-01-01",
            coverageEndDate = "2026-12-31",
            insuredAmount = 50000m,
            currencyCode = "MYR"
        },
        incidentDate = "2026-11-20",
        incidentLocation = "Kuala Lumpur",
        incidentDescription = "Storm damage to the vehicle.",
        motorDetails = new
        {
            vehicleRegistrationNumber = "ABC1234",
            vehicleMake = "Toyota",
            vehicleModel = "Vios"
        }
    };

    private static object CreatePropertyClaimRequest() => new
    {
        claimType = "property",
        claimantName = "John Tan",
        claimantEmail = "john@example.com",
        claimantPhone = "0123456789",
        policyDetails = new
        {
            policyNumber = "HOM-2026-001",
            policyholderName = "John Tan",
            coverageStartDate = "2026-01-01",
            coverageEndDate = "2026-12-31",
            insuredAmount = 500000m,
            currencyCode = "MYR"
        },
        incidentDate = "2026-11-20",
        incidentLocation = "Kuala Lumpur",
        incidentDescription = "Storm damage to the insured property.",
        propertyDetails = new
        {
            propertyAddress = "Jalan Ampang, Kuala Lumpur",
            propertyType = "Residential",
            damageDescription = "Roof damage caused by the storm."
        }
    };
}
