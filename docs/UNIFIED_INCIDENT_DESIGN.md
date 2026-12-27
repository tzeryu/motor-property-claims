# Unified Incident Management

## Purpose

A real-world event can affect multiple insured assets and policy lines. An Incident is the shared event record; each policy-specific Claim remains independent.

## Core rule

An Incident groups related Claims but does not combine them. Every Claim retains its own policy details and coverage validation, product-specific assessment, status, officer assignment, approval authority, decision, settlement and payment record.

## Implemented MVP

The preferred customer journey is a single First Notice of Loss (FNOL) submission:

- The claimant enters shared incident information once: incident date, location and description.
- The claimant supplies the separate policy and insured-asset details for each affected product.
- The MVP accepts one Motor claim, one Property claim, or both in the same request.
- The backend creates one Incident and separate policy-specific Claims.
- Incident and claims are saved together in one EF Core SaveChanges operation.
- Each claim retains its own claim number, policy snapshot, product-specific details and lifecycle.
- A claimant can retrieve the incident and its related claim references.
- The Angular claimant portal exposes a dedicated First Notice of Loss page at /claimant/incidents/new, while the existing single-claim submission page remains available.

The API also supports registering an incident separately and linking claims that were already submitted. Link operations require the same authenticated claimant, matching incident date and location, and a claim that is not already linked to a different incident.

### API

- POST /api/v1/incidents/first-notice — single-intake FNOL that creates the incident and one or two separate policy claims.
- POST /api/v1/incidents — register an incident without creating claims.
- GET /api/v1/incidents/{id} — retrieve the reporter's incident and linked claims.
- POST /api/v1/incidents/{id}/claims/{claimId} — link one of the reporter's existing claims.

## Current boundaries

The MVP uses the authenticated ASP.NET Identity user as the claimant identity. It does not yet have a canonical Customer aggregate or CustomerId independent of login identity. Policy details are still snapshots on claims; a central Policy registry and external policy-verification adapter are not implemented.

Shared document upload/storage and staff collaboration views are also not yet implemented. The incident first notice is available in the Angular claimant portal, but there is not yet a staff-side incident workspace or consolidated incident dashboard. The current endpoint shares the incident data, not uploaded binaries. A future document service should store each file once and link it to an incident and relevant claims through controlled metadata relationships.

## Follow-on milestones

1. Add a canonical Customer profile and stable CustomerId independent of login identity.
2. Add a policy registry and policy verification adapter to validate each policy independently.
3. Add shared document metadata and storage with IncidentDocument and ClaimDocument links. Store each binary once and authorise access per linked claim.
4. Add an incident-level factual timeline; keep confidential claim assessment notes claim-scoped.
5. Add staff-side related-claim visibility with assignment- and role-aware authorisation.
6. Add grounded AI incident summaries and cross-claim inconsistency suggestions. AI must not approve/reject claims or calculate settlements.

## AI integration direction

AI may summarise incident reports, extract structured facts, surface related claim context and flag potential inconsistencies for human review. Deterministic backend relationships remain authoritative. Claim decisions, coverage evaluation and settlement calculations remain governed by the existing backend business rules.
