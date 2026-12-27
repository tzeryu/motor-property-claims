# Unified Incident Management

## Purpose
A real-world event can affect multiple insured assets and policy lines. An Incident is the shared event record; each policy-specific Claim remains independent.

## Core rule
An Incident groups related Claims but does not combine them. Each Claim retains its own policy snapshot and coverage validation, product-specific assessment, status, officer assignment, approval authority, decision, settlement and payment record.

## Implemented MVP boundary
- An authenticated claimant can register an incident.
- An incident is owned by the Identity user who reported it.
- The claimant can link only their own previously submitted claims.
- Claim incident date and location must match the incident record.
- One claim may be linked to at most one incident.
- Claim-level workflows remain unchanged.

This is a foundation, not yet a unified Customer 360. Policy details remain snapshots on claims; Identity users are not a canonical customer master. Document storage, shared document access and staff collaboration are not yet implemented.

## API
- POST /api/v1/incidents — register an incident.
- GET /api/v1/incidents/{id} — retrieve the reporter's incident and linked claims.
- POST /api/v1/incidents/{id}/claims/{claimId} — link one of the reporter's claims.

## Follow-on milestones
1. Add a canonical Customer profile and stable CustomerId independent of login identity.
2. Add a policy registry and policy verification adapter.
3. Add document metadata/storage with IncidentDocument and ClaimDocument links. Store each binary once and enforce access checks for every linked claim.
4. Add an incident-level factual timeline; keep confidential claim assessment notes claim-scoped.
5. Add staff-side related-claim visibility with assignment/role-aware authorisation.
6. Add grounded AI incident summaries and cross-claim inconsistency suggestions. AI must not approve/reject claims or calculate settlements.

## Future single-notice workflow
The current API registers an incident and subsequently links existing claims. A single multi-asset FNOL transaction that creates multiple policy-specific claims should be built only after the Customer and Policy models are available, so each policy can be verified independently and the operation can be transactional.
