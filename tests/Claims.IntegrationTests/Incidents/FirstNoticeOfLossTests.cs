using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Claims.IntegrationTests.Infrastructure;
using Xunit;

namespace Claims.IntegrationTests.Incidents;

public sealed class FirstNoticeOfLossTests
{
    [Fact]
    public async Task SingleFirstNotice_CreatesSeparateMotorAndPropertyClaims()
    {
        using var factory = new ClaimsApiFactory();
        try
        {
            await factory.InitializeDatabaseAsync();
            using var client = factory.CreateAuthenticatedClient("Claimant");

            var response = await client.PostAsJsonAsync(
                "/api/v1/incidents/first-notice",
                new
                {
                    claimantName = "John Tan",
                    claimantEmail = "john@example.com",
                    claimantPhone = "0123456789",
                    incidentDate = "2026-11-20",
                    location = "Kuala Lumpur",
                    description = "A severe storm damaged the house roof and the vehicle parked outside.",
                    claims = new object[]
                    {
                        new
                        {
                            claimType = "motor",
                            policyDetails = new
                            {
                                policyNumber = "MOT-2026-101",
                                policyholderName = "John Tan",
                                coverageStartDate = "2026-01-01",
                                coverageEndDate = "2026-12-31",
                                insuredAmount = 50000m,
                                currencyCode = "MYR"
                            },
                            motorDetails = new
                            {
                                vehicleRegistrationNumber = "ABC1234",
                                vehicleMake = "Toyota",
                                vehicleModel = "Vios"
                            }
                        },
                        new
                        {
                            claimType = "property",
                            policyDetails = new
                            {
                                policyNumber = "HOM-2026-101",
                                policyholderName = "John Tan",
                                coverageStartDate = "2026-01-01",
                                coverageEndDate = "2026-12-31",
                                insuredAmount = 500000m,
                                currencyCode = "MYR"
                            },
                            propertyDetails = new
                            {
                                propertyAddress = "Jalan Ampang, Kuala Lumpur",
                                propertyType = "Residential",
                                damageDescription = "Roof tiles and ceiling damaged by the storm."
                            }
                        }
                    }
                });

            Assert.Equal(HttpStatusCode.Created, response.StatusCode);

            using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            var root = document.RootElement;
            var incidentId = root.GetProperty("id").GetGuid();
            Assert.Equal("Kuala Lumpur", root.GetProperty("location").GetString());

            var claims = root.GetProperty("claims");
            Assert.Equal(2, claims.GetArrayLength());
            Assert.Contains(claims.EnumerateArray(), claim =>
                claim.GetProperty("claimType").GetString() == "Motor" &&
                claim.GetProperty("policyNumber").GetString() == "MOT-2026-101");
            Assert.Contains(claims.EnumerateArray(), claim =>
                claim.GetProperty("claimType").GetString() == "Property" &&
                claim.GetProperty("policyNumber").GetString() == "HOM-2026-101");

            foreach (var claim in claims.EnumerateArray())
            {
                var claimId = claim.GetProperty("id").GetGuid();
                var claimResponse = await client.GetAsync($"/api/v1/claims/{claimId}");
                Assert.Equal(HttpStatusCode.OK, claimResponse.StatusCode);

                using var claimDocument = JsonDocument.Parse(
                    await claimResponse.Content.ReadAsStringAsync());
                Assert.Equal(
                    incidentId,
                    claimDocument.RootElement.GetProperty("incidentId").GetGuid());
            }

            var retrieveIncident = await client.GetAsync($"/api/v1/incidents/{incidentId}");
            Assert.Equal(HttpStatusCode.OK, retrieveIncident.StatusCode);

            // Claims staff can retrieve the shared incident and see the linked
            // Motor/Property claim references from their review workflow.
            using var officerClient = factory.CreateAuthenticatedClient("ClaimsOfficer");
            var officerIncidentResponse = await officerClient.GetAsync(
                $"/api/v1/incidents/{incidentId}");
            Assert.Equal(HttpStatusCode.OK, officerIncidentResponse.StatusCode);

            using var officerIncidentDocument = JsonDocument.Parse(
                await officerIncidentResponse.Content.ReadAsStringAsync());
            Assert.Equal(
                2,
                officerIncidentDocument.RootElement.GetProperty("claims").GetArrayLength());
        }
        finally
        {
            await factory.DeleteDatabaseAsync();
        }
    }

    [Fact]
    public async Task FirstNotice_WithDuplicateProductType_ReturnsBadRequest()
    {
        using var factory = new ClaimsApiFactory();
        try
        {
            await factory.InitializeDatabaseAsync();
            using var client = factory.CreateAuthenticatedClient("Claimant");

            var response = await client.PostAsJsonAsync(
                "/api/v1/incidents/first-notice",
                new
                {
                    claimantName = "John Tan",
                    claimantEmail = "john@example.com",
                    claimantPhone = "0123456789",
                    incidentDate = "2026-11-20",
                    location = "Kuala Lumpur",
                    description = "Storm damage.",
                    claims = new[]
                    {
                        new
                        {
                            claimType = "motor",
                            policyDetails = new
                            {
                                policyNumber = "MOT-2026-201",
                                policyholderName = "John Tan",
                                coverageStartDate = "2026-01-01",
                                coverageEndDate = "2026-12-31",
                                insuredAmount = 50000m,
                                currencyCode = "MYR"
                            },
                            motorDetails = new
                            {
                                vehicleRegistrationNumber = "ABC1234",
                                vehicleMake = "Toyota",
                                vehicleModel = "Vios"
                            }
                        },
                        new
                        {
                            claimType = "motor",
                            policyDetails = new
                            {
                                policyNumber = "MOT-2026-202",
                                policyholderName = "John Tan",
                                coverageStartDate = "2026-01-01",
                                coverageEndDate = "2026-12-31",
                                insuredAmount = 60000m,
                                currencyCode = "MYR"
                            },
                            motorDetails = new
                            {
                                vehicleRegistrationNumber = "XYZ9876",
                                vehicleMake = "Honda",
                                vehicleModel = "City"
                            }
                        }
                    }
                });

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }
        finally
        {
            await factory.DeleteDatabaseAsync();
        }
    }
}
