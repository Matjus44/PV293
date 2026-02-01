# Sledování a kontrola kvality výrobků

## System Specification for Event Storming

---

## 1. Original Assignment

**Czech (Original):**
> Vytvořte systém, který kontroluje kvalitu výrobků a zaznamenává inspekční data. Data mohou být poskytnuta automatizovaných řešením (např. CNC měřící systém, vizuální inspekce) a ruční kontrol provedené člověkem.

**English Translation:**
> Create a system that monitors product quality and records inspection data. Data can be provided by automated solutions (e.g., CNC measurement systems, visual inspection) and manual inspections performed by humans.

**Expanded Scope:**
The system has been expanded to include equipment management and non-conformance handling to provide a complete quality control workflow.

---

## 2. Core Requirements

| Requirement | Description |
|-------------|-------------|
| **Quality Monitoring** | System must evaluate whether products meet defined quality standards |
| **Inspection Recording** | All inspection data must be persisted |
| **Automated Data Ingestion** | Accept data from CNC measurement systems, visual inspection systems, and other automated sources via API |
| **Manual Data Ingestion** | Accept inspection data entered manually by human inspectors |
| **Quality Evaluation** | System must determine pass/fail status based on defined rules and thresholds |
| **Equipment Management** | Track inspection equipment, calibration status, and maintenance |
| **Non-Conformance Handling** | Manage failed inspections through investigation, disposition, corrective action, and closure workflow |

---

## 3. Architecture Overview

### 3.1 Architecture Style
- **Microservices architecture**
- **Event-driven integration** via message broker (loose coupling between services)
- **REST API** for external clients and UI
- **4 bounded contexts / services**

### 3.2 Bounded Contexts

| Service | Responsibility |
|---------|----------------|
| **Product Service** | Product definitions, parameters, quality rules |
| **Equipment Service** | Inspection equipment registry, calibration, maintenance |
| **Inspection Service** | Inspection data ingestion, evaluation, result recording |
| **Non-Conformance Service** | NCR lifecycle management, corrective actions, verification |

### 3.3 High-Level Architecture

```
┌─────────────────────────────────────────────────────────────────────────────────┐
│                              External Systems                                    │
│              (CNC Systems, Visual Inspection, Human Operators)                   │
└───────────────────────────────────────┬─────────────────────────────────────────┘
                                        │ REST API
                                        ▼
┌─────────────────────────────────────────────────────────────────────────────────┐
│                                                                                  │
│  ┌─────────────────┐  ┌─────────────────┐  ┌─────────────────┐  ┌─────────────────┐
│  │     Product     │  │    Equipment    │  │   Inspection    │  │ Non-Conformance │
│  │     Service     │  │     Service     │  │     Service     │  │     Service     │
│  └────────┬────────┘  └────────┬────────┘  └────────┬────────┘  └────────┬────────┘
│           │                    │                    │                    │        │
│           │                    │                    │                    │        │
│           └──────────────┬─────┴────────────┬───────┴────────────┬───────┘        │
│                          │                  │                    │                │
│                          ▼                  ▼                    ▼                │
│                    ┌─────────────────────────────────────────────────┐            │
│                    │              Message Broker                     │            │
│                    │               (RabbitMQ)                        │            │
│                    └─────────────────────────────────────────────────┘            │
│                                                                                  │
└─────────────────────────────────────────────────────────────────────────────────┘
                                        │
                                        ▼
                          ┌─────────────────────────┐
                          │       PostgreSQL        │
                          │                         │
                          │  • product schema       │
                          │  • equipment schema     │
                          │  • inspection schema    │
                          │  • ncr schema           │
                          └─────────────────────────┘
```

### 3.4 Event-Driven Integration

Services communicate via domain events published to a message broker. Each service maintains local caches of data it needs from other contexts.

**Event Flows:**

```
Product Service ──── QualityRuleCreated/Updated/Deleted ────► Inspection Service (local rules cache)

Equipment Service ── EquipmentStatusChanged ────────────────► Inspection Service (local equipment status cache)
                  ── CalibrationRecorded ───────────────────►
                  ── EquipmentFlagged ──────────────────────►

Inspection Service ─ InspectionCompleted ───────────────────► Equipment Service (tracks results per equipment)
                   ─ InspectionFailed ──────────────────────► Non-Conformance Service (creates NCR)
                   ─ InspectionPassed ──────────────────────► Non-Conformance Service (verification)

Non-Conformance ──── ReInspectionScheduled ─────────────────► Inspection Service
```

---

## 4. Service Specifications

### 4.1 Product Service

**Purpose:** Manages product definitions, their measurable parameters, and quality thresholds.

**Responsibilities:**
- CRUD operations for products
- Define measurable parameters per product type
- Define quality rules and thresholds per parameter
- Publish events when rules change (for Inspection Service cache sync)

**Domain Entities:**

| Entity | Description |
|--------|-------------|
| `Product` | A product type that can be inspected |
| `Parameter` | A measurable property of a product (e.g., length, weight, color score) |
| `QualityRuleVersion` | A versioned definition of acceptable values/ranges for a parameter |

**Example Data Structure:**

```
Product
├── Id: GUID
├── Name: string
├── Code: string (SKU/internal code)
├── Description: string
├── IsActive: bool
├── CreatedAt: DateTime
├── UpdatedAt: DateTime
└── Parameters[]
    ├── Id: GUID
    ├── Name: string (e.g., "Length", "Weight", "Surface Quality Score")
    ├── Unit: string (e.g., "mm", "kg", "score")
    ├── DataType: enum (Numeric, Boolean, String)
    ├── CurrentRuleVersionId: GUID (pointer to current rule version)
    └── CurrentRuleVersion
        ├── Id: GUID
        ├── ParameterId: GUID
        ├── Version: int
        ├── RuleType: enum (Range, Exact, Minimum, Maximum, Tolerance)
        ├── MinValue: decimal? (for Range, Minimum)
        ├── MaxValue: decimal? (for Range, Maximum)
        ├── ExpectedValue: decimal? (for Exact)
        ├── Tolerance: decimal? (for Tolerance: ExpectedValue ± Tolerance)
        ├── AllowedValues: string[]? (for String DataType)
        ├── ValidFrom: DateTime
        └── ValidTo: DateTime? (NULL = current)
```

**API Endpoints (Public):**

| Method | Endpoint | Description |
|--------|----------|-------------|
| GET | `/api/products` | List all products |
| GET | `/api/products/{id}` | Get product by ID |
| GET | `/api/products/{id}/details` | Get product with parameters and rules |
| POST | `/api/products` | Create new product |
| PUT | `/api/products/{id}` | Update product |
| DELETE | `/api/products/{id}` | Soft-delete product |
| GET | `/api/products/{productId}/parameters` | List parameters for product |
| GET | `/api/products/{productId}/parameters/{parameterId}` | Get parameter by ID |
| POST | `/api/products/{productId}/parameters` | Add parameter to product |
| PUT | `/api/products/{productId}/parameters/{parameterId}` | Update parameter |
| DELETE | `/api/products/{productId}/parameters/{parameterId}` | Delete parameter |
| GET | `/api/products/{productId}/parameters/{parameterId}/rules` | List all rule versions |
| GET | `/api/products/{productId}/parameters/{parameterId}/rules/current` | Get current rule |
| POST | `/api/products/{productId}/parameters/{parameterId}/rules` | Create new rule version |
| PUT | `/api/products/{productId}/parameters/{parameterId}/rules` | Update current rule |
| DELETE | `/api/products/{productId}/parameters/{parameterId}/rules` | Delete current rule |

**Published Events:**

| Event | Trigger | Payload |
|-------|---------|---------|
| `ProductCreated` | New product created | productId, name, code, description |
| `ProductUpdated` | Product details changed | productId, name, code, description |
| `ProductDeleted` | Product soft-deleted | productId |
| `ParameterAdded` | Parameter added to product | productId, parameterId, name, unit, dataType |
| `QualityRuleCreated` | New rule version created | productId, parameterId, ruleVersionId, version, ruleType, values |
| `QualityRuleUpdated` | Rule modified (new version) | productId, parameterId, ruleVersionId, version, ruleType, values |
| `QualityRuleDeleted` | Rule deleted | productId, parameterId, deletedRuleVersionId, deletedVersion |
| `ProductScraped` | Product scrapped (from NCR) | productId, ncrId |

---

### 4.2 Equipment Service

**Purpose:** Manages inspection equipment registry, calibration records, and maintenance tracking.

**Responsibilities:**
- Register and manage inspection equipment (CNC measurement systems, visual inspection cameras, sensors)
- Track calibration status and validity periods
- Track maintenance events
- Publish equipment status changes for Inspection Service validation
- Flag equipment based on consecutive inspection failures

**Domain Entities:**

| Entity | Description |
|--------|-------------|
| `Equipment` | An inspection device (CNC measurement system, visual inspection camera, etc.) |
| `CalibrationRecord` | A record of calibration performed on equipment |
| `MaintenanceEvent` | A maintenance activity performed on equipment |

**Example Data Structure:**

```
Equipment
├── Id: GUID
├── Identifier: string (unique machine ID, e.g., "CNC-HALL-A-001")
├── Name: string (human-readable name)
├── Type: enum (CNC, VisualSystem, Sensor, Other)
├── Location: string
├── Status: enum (Operational, Maintenance, Offline, Flagged)
├── ConsecutiveFailureCount: int
├── CalibrationValidUntil: DateTime?
├── CreatedAt: DateTime
├── UpdatedAt: DateTime
├── CalibrationRecords[]
│   ├── Id: GUID
│   ├── EquipmentId: GUID
│   ├── CalibratedAt: DateTime
│   ├── CalibratedBy: string
│   ├── ValidUntil: DateTime
│   ├── CertificateReference: string?
│   ├── Notes: string?
│   └── CreatedAt: DateTime
└── MaintenanceEvents[]
    ├── Id: GUID
    ├── EquipmentId: GUID
    ├── Type: enum (Scheduled, Corrective, Calibration)
    ├── StartedAt: DateTime
    ├── CompletedAt: DateTime?
    ├── PerformedBy: string
    ├── Description: string
    └── Notes: string?
```

**API Endpoints (Public):**

| Method | Endpoint | Description |
|--------|----------|-------------|
| GET | `/api/equipment` | List all equipment |
| GET | `/api/equipment/{id}` | Get equipment details with calibration history |
| GET | `/api/equipment/flagged` | List equipment flagged for maintenance |
| POST | `/api/equipment` | Register new equipment |
| PUT | `/api/equipment/{id}` | Update equipment |
| DELETE | `/api/equipment/{id}` | Decommission equipment |
| POST | `/api/equipment/{id}/mark-operational` | Mark equipment as operational |
| POST | `/api/equipment/{id}/flag` | Flag equipment for maintenance |
| POST | `/api/equipment/{id}/calibration` | Record calibration |
| POST | `/api/equipment/{id}/calibration/invalidate` | Invalidate current calibration |
| POST | `/api/equipment/{id}/maintenance/start` | Start maintenance |
| POST | `/api/equipment/{id}/maintenance/complete` | Complete maintenance |
| POST | `/api/equipment/{id}/inspect` | Perform preliminary inspection |

**Published Events:**

| Event | Trigger | Payload |
|-------|---------|---------|
| `EquipmentRegistered` | New equipment registered | equipmentId, identifier, name, type, location, status |
| `EquipmentUpdated` | Equipment details changed | equipmentId, identifier, name, location |
| `EquipmentDecommissioned` | Equipment decommissioned | equipmentId |
| `EquipmentStatusChanged` | Equipment status updated | equipmentId, identifier, status, calibrationValidUntil |
| `CalibrationRecorded` | Calibration performed | equipmentId, calibrationRecordId, calibratedAt, calibratedBy, validUntil, certificateReference |
| `CalibrationExpired` | Calibration validity passed | equipmentId |
| `CalibrationInvalidated` | Calibration manually invalidated | equipmentId, reason, invalidatedBy |
| `EquipmentFlagged` | Consecutive failures threshold exceeded | equipmentId, reason, consecutiveFailureCount |
| `MaintenanceStarted` | Maintenance begun | equipmentId, maintenanceEventId, maintenanceType, performedBy |
| `MaintenanceCompleted` | Maintenance finished | equipmentId, maintenanceEventId |
| `EquipmentOperational` | Equipment returned to service | equipmentId |
| `EquipmentInspected` | Preliminary inspection performed | equipmentId, inspectedBy, inspectionResult, notes |

**Subscribed Events:**

| Event | Source | Action |
|-------|--------|--------|
| `InspectionCompleted` | Inspection Service | Track result, increment/reset consecutive failure count |
| `EquipmentRegistered` | Self (internal) | Publish EquipmentStatusChanged |
| `EquipmentUpdated` | Self (internal) | Publish EquipmentStatusChanged |
| `EquipmentDecommissioned` | Self (internal) | Publish EquipmentStatusChanged |
| `EquipmentOperational` | Self (internal) | Publish EquipmentStatusChanged |
| `EquipmentFlagged` | Self (internal) | Publish EquipmentStatusChanged |
| `CalibrationRecorded` | Self (internal) | Publish EquipmentStatusChanged |
| `MaintenanceStarted` | Self (internal) | Publish EquipmentStatusChanged |
| `MaintenanceCompleted` | Self (internal) | Publish EquipmentStatusChanged |

**Business Logic:**

1. **Calibration Validity Check**: Equipment is only valid for inspections if `CalibrationValidUntil > now()` AND `Status = Operational`.

2. **Consecutive Failure Policy**: If equipment produces N consecutive failed inspections (configurable, default=5), automatically set `Status = Flagged` and publish `EquipmentFlagged` event.

3. **Calibration Expiry Policy**: Daily background job checks for equipment where `CalibrationValidUntil < now()`. Sets status and publishes `CalibrationExpired`.

---

### 4.3 Inspection Service

**Purpose:** Ingests, stores, and evaluates inspection data from all sources.

**Responsibilities:**
- Receive inspection data from automated systems (API)
- Receive inspection data from manual entry (API)
- Store all inspection records
- Validate equipment status before accepting automated inspections
- Evaluate inspections against quality rules (from local cache)
- Mark pass/fail status with failure reasons
- Publish inspection results for downstream services

**Domain Entities:**

| Entity | Description |
|--------|-------------|
| `Inspection` | A single inspection event for one product unit |
| `Measurement` | A single measured value for one parameter |
| `InspectionSource` | Metadata about who/what performed the inspection |
| `QualityRulesCache` | Local cache of quality rules from Product Service |
| `EquipmentStatusCache` | Local cache of equipment status from Equipment Service |

**Example Data Structure:**

```
Inspection
├── Id: GUID
├── ProductId: GUID (reference to Product Service)
├── EquipmentId: GUID? (reference to Equipment Service, NULL for manual)
├── Status: enum (Pending, Passed, Failed, EvaluationFailed, Rejected)
├── RejectionReason: string? (if Status = Rejected, e.g., "Equipment not calibrated")
├── InspectedAt: DateTime
├── CreatedAt: DateTime
├── EvaluatedAt: DateTime? (NULL until evaluation completes)
├── EvaluationError: string? (error details if EvaluationFailed)
├── Source
│   ├── Type: enum (CNC, VisualSystem, Manual)
│   ├── Identifier: string (machine ID, system name, or inspector ID)
│   └── Name: string (human-readable name)
├── Measurements[]
│   ├── Id: GUID
│   ├── ParameterId: GUID (reference to Parameter in Product Service)
│   ├── ParameterName: string (denormalized for query performance)
│   ├── MeasuredValue: string (stored as string, parsed based on DataType)
│   ├── RuleVersionId: GUID? (FK to quality_rules_versions, NULL until evaluated)
│   ├── IsWithinSpec: bool? (NULL until evaluated)
│   └── DeviationNote: string? (reason for failure if applicable)
└── OverallNotes: string? (inspector comments)

QualityRulesCache
├── ProductId: GUID
├── ParameterId: GUID
├── RuleVersionId: GUID
├── RuleType: enum
├── MinValue: decimal?
├── MaxValue: decimal?
├── ExpectedValue: decimal?
├── Tolerance: decimal?
├── AllowedValues: string[]?
├── SyncedAt: DateTime
└── Version: int

EquipmentStatusCache
├── EquipmentId: GUID
├── Identifier: string
├── Status: enum (Operational, Maintenance, Offline, Flagged)
├── CalibrationValidUntil: DateTime?
├── SyncedAt: DateTime
└── Version: int
```

**API Endpoints:**

| Method | Endpoint | Description |
|--------|----------|-------------|
| POST | `/api/inspections` | Submit new inspection (manual or automated) |
| GET | `/api/inspections` | List inspections (with filters) |
| GET | `/api/inspections/{id}` | Get inspection detail |

**Inspection Submission Payload:**

```json
{
  "productId": "guid",
  "equipmentId": "guid (optional, required for automated)",
  "source": {
    "type": "CNC | VisualSystem | Manual",
    "identifier": "CNC-001 | inspector-tobias",
    "name": "CNC Machine Hall A | Tobiáš Frajka"
  },
  "inspectedAt": "2026-01-15T10:30:00Z",
  "measurements": [
    {
      "parameterId": "guid",
      "measuredValue": "150.2"
    }
  ],
  "notes": "Optional inspector notes"
}
```

**Published Events:**

| Event | Trigger | Payload |
|-------|---------|---------|
| `InspectionSubmitted` | New inspection received | inspectionId, productId, equipmentId, sourceType |
| `InspectionPassed` | Evaluation completed, all measurements within spec | inspectionId, productId, equipmentId |
| `InspectionFailed` | Evaluation completed, one or more measurements out of spec | inspectionId, productId, equipmentId, failedMeasurements[] |
| `InspectionRejected` | Equipment validation failed | inspectionId, equipmentId, reason |
| `InspectionCompleted` | Any inspection finished (passed or failed) | inspectionId, productId, equipmentId, status |
| `EquipmentChosen` | Equipment selected for inspection | inspectionId, equipmentId, equipmentIdentifier |
| `InspectionDataRecorded` | Inspection data saved | inspectionId, productId, measurementCount |
| `EquipmentApproved` | Equipment validation passed | inspectionId, equipmentId |
| `EquipmentRejected` | Equipment validation failed | inspectionId, equipmentId, reason |
| `InspectionEvaluated` | Measurements evaluated | inspectionId, productId, passedCount, failedCount |
| `EvaluationResultRecorded` | Final evaluation result | inspectionId, allPassed |

**Subscribed Events:**

| Event | Source | Action |
|-------|--------|--------|
| `QualityRuleCreated` | Product Service | Add to local rules cache |
| `QualityRuleUpdated` | Product Service | Update local rules cache |
| `QualityRuleDeleted` | Product Service | Remove from local rules cache |
| `EquipmentRegistered` | Equipment Service | Add to local equipment status cache |
| `EquipmentStatusChanged` | Equipment Service | Update local equipment status cache |
| `ReInspectionScheduled` | Non-Conformance Service | Create pending inspection record |

**Business Logic:**

1. **Equipment Validation Policy**: For automated inspections (CNC, VisualSystem), before recording data:
   - Check equipment exists in local cache
   - Check `Status = Operational`
   - Check `CalibrationValidUntil > now()`
   - If any check fails, reject inspection with reason

2. **Evaluation Logic Policy**: After data recorded, evaluate against quality rules from local cache:
   - Apply rule type (Range, Tolerance, etc.)
   - Mark each measurement pass/fail
   - Set overall inspection status

---

### 4.4 Non-Conformance Service

**Purpose:** Manages the lifecycle of Non-Conformance Reports (NCRs) from creation through resolution.

**Responsibilities:**
- Create NCRs when inspections fail
- Track investigation and root cause analysis
- Manage disposition decisions (scrap, rework, use-as-is)
- Track corrective and preventive actions
- Coordinate re-inspection for verification
- Detect recurring issues (systemic problems)

**Domain Entities:**

| Entity | Description |
|--------|-------------|
| `NonConformanceReport` | An NCR tracking a failed inspection through resolution |
| `CorrectiveAction` | An action taken to address the non-conformance |
| `RootCauseAnalysis` | Documentation of why the non-conformance occurred |

**Example Data Structure:**

```
NonConformanceReport
├── Id: GUID
├── InspectionId: GUID (reference to failed inspection)
├── ProductId: GUID
├── Status: enum (Open, UnderInvestigation, RootCauseIdentified, DispositionPending, 
│                 AwaitingApproval, DispositionDecided, ActionRequired, ActionInProgress, 
│                 VerificationRequired, Closed)
├── AssignedTo: string? (investigator)
├── RootCause: string?
├── RootCauseCategory: enum? (Equipment, Material, Process, Human, Design, Other)
├── Disposition: enum? (Scrap, Rework, UseAsIs)
├── DispositionApprovedBy: string? (required for UseAsIs)
├── DispositionApprovedAt: DateTime?
├── ReInspectionId: GUID? (reference to verification inspection)
├── CreatedAt: DateTime
├── UpdatedAt: DateTime
├── ClosedAt: DateTime?
├── ClosedBy: string?
├── Notes: string?
└── CorrectiveActions[]
    ├── Id: GUID
    ├── NCRId: GUID
    ├── Description: string
    ├── Type: enum (Corrective, Preventive)
    ├── Status: enum (Defined, InProgress, Implemented, Verified)
    ├── AssignedTo: string
    ├── DueDate: DateTime?
    ├── CompletedAt: DateTime?
    └── Notes: string?
```

**API Endpoints:**

| Method | Endpoint | Description |
|--------|----------|-------------|
| POST | `/api/ncr` | Create new NCR |
| GET | `/api/ncr` | List NCRs (with filters) |
| GET | `/api/ncr/{id}` | Get NCR detail |
| GET | `/api/ncr/open` | List open NCRs |
| GET | `/api/ncr/systemic-issues` | List detected systemic issues |
| PUT | `/api/ncr/{id}/assign` | Assign investigator |
| PUT | `/api/ncr/{id}/root-cause` | Record root cause |
| PUT | `/api/ncr/{id}/disposition` | Set disposition |
| PUT | `/api/ncr/{id}/approve` | Approve use-as-is disposition |
| POST | `/api/ncr/{id}/corrective-action` | Add corrective action |
| GET | `/api/ncr/{id}/corrective-action` | List corrective actions for NCR |
| PUT | `/api/ncr/{id}/corrective-action/{actionId}` | Update corrective action |
| PUT | `/api/ncr/{id}/corrective-action/{actionId}/start` | Start corrective action |
| PUT | `/api/ncr/{id}/corrective-action/{actionId}/implement` | Mark action implemented |
| POST | `/api/ncr/{id}/request-verification` | Request re-inspection |
| PUT | `/api/ncr/{id}/close` | Close NCR |

**Published Events:**

| Event | Trigger | Payload |
|-------|---------|---------|
| `NcrCreated` | Failed inspection received | ncrId, inspectionId, productId |
| `NcrAssigned` | Investigator assigned | ncrId, assignedTo |
| `RootCauseRecorded` | Root cause documented | ncrId, rootCause, rootCauseCategory |
| `DispositionDecided` | Disposition set | ncrId, disposition |
| `ApprovalRequested` | UseAsIs disposition needs approval | ncrId, disposition |
| `DispositionApproved` | Use-as-is approved | ncrId, approvedBy |
| `CorrectiveActionDefined` | New action created | ncrId, actionId, description, type, assignedTo |
| `CorrectiveActionStarted` | Action work started | ncrId, actionId, startedBy |
| `CorrectiveActionImplemented` | Action completed | ncrId, actionId |
| `ReInspectionScheduled` | Verification requested | ncrId, productId, reason |
| `NcrClosed` | NCR resolved | ncrId, disposition, resolutionTime, closedBy |
| `SystemicIssueDetected` | Recurring root cause detected | rootCauseCategory, affectedProductIds[], ncrIds[], occurrenceCount |

**Subscribed Events:**

| Event | Source | Action |
|-------|--------|--------|
| `InspectionFailed` | Inspection Service | Create new NCR |
| `InspectionPassed` | Inspection Service | If awaiting verification, record verification and allow closure |
| `InspectionSubmitted` | Inspection Service | Track inspection submission |

**Business Logic:**

1. **State Machine**: NCR progresses through defined states. Transitions are validated:
   - Cannot close without disposition
   - Cannot close without verification (if rework disposition)
   - UseAsIs requires approval before proceeding

2. **Auto-Disposition Policy**: Based on defect severity and product category, suggest disposition:
   - Critical defect → Suggest Scrap
   - Minor defect on non-cosmetic → Suggest UseAsIs
   - Reworkable defect → Suggest Rework

3. **Recurrence Detection Policy**: When root cause is recorded:
   - Check for N NCRs (configurable, default=3) with same root cause category in past 30 days
   - If threshold exceeded, publish `SystemicIssueDetected` event
   - Flag NCR as part of systemic issue

4. **Rework Scheduling Policy**: When disposition = Rework and corrective action implemented:
   - Publish `ReInspectionScheduled` event for Inspection Service

---

## 5. Inter-Service Communication

### 5.1 Overview

Services communicate via domain events published to RabbitMQ. No synchronous inter-service REST calls. Each service maintains local caches of data it needs from other contexts.

### 5.2 Event-Driven Architecture

```
┌─────────────────────────────────────────────────────────────────────────────────────┐
│                                                                                     │
│  ┌─────────────────┐                                         ┌─────────────────┐   │
│  │  Product        │─── QualityRuleCreated ─────────────────►│  Inspection     │   │
│  │  Service        │─── QualityRuleUpdated ─────────────────►│  Service        │   │
│  │                 │─── QualityRuleDeleted ─────────────────►│                 │   │
│  └─────────────────┘                                         │  (rules cache)  │   │
│                                                              └────────┬────────┘   │
│                                                                       │            │
│  ┌─────────────────┐                                                  │            │
│  │  Equipment      │─── EquipmentStatusChanged ──────────────────────►│            │
│  │  Service        │─── CalibrationRecorded ─────────────────────────►│            │
│  │                 │─── EquipmentFlagged ────────────────────────────►│            │
│  │                 │                                                  │            │
│  │  (failure       │◄── InspectionCompleted ─────────────────────────┤            │
│  │   tracking)     │                                                  │            │
│  └─────────────────┘                                                  │            │
│                                                                       │            │
│  ┌─────────────────┐                                                  │            │
│  │ Non-Conformance │◄── InspectionFailed ────────────────────────────┤            │
│  │  Service        │◄── InspectionPassed ────────────────────────────┤            │
│  │                 │                                                  │            │
│  │                 │─── ReInspectionScheduled ───────────────────────►│            │
│  └─────────────────┘                                                  │            │
│                                                                       │            │
│                              RabbitMQ                                 │            │
└─────────────────────────────────────────────────────────────────────────────────────┘
```

### 5.3 Event Payload Examples

**QualityRuleUpdated:**
```json
{
  "eventType": "QualityRuleUpdated",
  "timestamp": "2026-01-15T10:30:00Z",
  "payload": {
    "productId": "guid",
    "parameterId": "guid",
    "ruleVersionId": "guid",
    "ruleType": "Tolerance",
    "expectedValue": 150.0,
    "tolerance": 0.3
  }
}
```

**EquipmentStatusChanged:**
```json
{
  "eventType": "EquipmentStatusChanged",
  "timestamp": "2026-01-15T10:30:00Z",
  "payload": {
    "equipmentId": "guid",
    "identifier": "CNC-HALL-A-001",
    "status": "Operational",
    "calibrationValidUntil": "2026-06-15T00:00:00Z"
  }
}
```

**InspectionFailed:**
```json
{
  "eventType": "InspectionFailed",
  "timestamp": "2026-01-15T10:35:00Z",
  "payload": {
    "inspectionId": "guid",
    "productId": "guid",
    "equipmentId": "guid",
    "failedMeasurements": [
      {
        "parameterId": "guid",
        "parameterName": "Length",
        "measuredValue": "152.0",
        "expectedValue": "150.0",
        "tolerance": "0.5"
      }
    ]
  }
}
```

### 5.4 Local Cache Management

Each service maintains local caches that are updated via events:

**Inspection Service Caches:**

| Cache | Source | Updated By Events |
|-------|--------|-------------------|
| `QualityRulesCache` | Product Service | QualityRuleCreated, QualityRuleUpdated, QualityRuleDeleted |
| `EquipmentStatusCache` | Equipment Service | EquipmentStatusChanged, CalibrationRecorded, EquipmentFlagged |

**Cache Sync Strategy:**
1. On service startup, if cache is empty, request full sync via dedicated endpoint (one-time bootstrap)
2. During normal operation, update cache incrementally via events
3. Store `SyncedAt` timestamp and event `Version` for consistency tracking

### 5.5 Error Handling

| Scenario | Behavior |
|----------|----------|
| Message broker unavailable | Retry with exponential backoff, log to dead-letter queue after N retries |
| Event processing fails | Retry, then move to dead-letter queue for manual inspection |
| Cache miss (rule not found) | Log warning, attempt evaluation anyway or reject with clear error |
| Stale cache suspected | Trigger manual cache refresh via admin endpoint |

---

## 6. Technology Stack

| Component | Technology |
|-----------|------------|
| **Language** | C# (.NET 10) |
| **Framework** | ASP.NET Core Web API |
| **Database** | PostgreSQL (single instance, separate schemas per service) |
| **ORM** | Entity Framework Core 10 |
| **Message Broker** | RabbitMQ |
| **Messaging Library** | MassTransit 8.3.5 |
| **Containerization** | Docker + Docker Compose |
| **API Documentation** | Swagger/OpenAPI |

---

## 7. Database Schema Overview

**Single PostgreSQL instance with four schemas. Each service accesses only its own schema.**

### 7.1 Product Schema (`product`)

```sql
CREATE SCHEMA product;

CREATE TABLE product.products (
    id UUID PRIMARY KEY,
    name VARCHAR(255) NOT NULL,
    code VARCHAR(100) UNIQUE NOT NULL,
    description TEXT,
    is_active BOOLEAN DEFAULT TRUE,
    created_at TIMESTAMP NOT NULL,
    updated_at TIMESTAMP NOT NULL
);

CREATE TABLE product.parameters (
    id UUID PRIMARY KEY,
    product_id UUID REFERENCES product.products(id),
    name VARCHAR(255) NOT NULL,
    unit VARCHAR(50),
    data_type VARCHAR(20) NOT NULL,
    current_rule_version_id UUID,
    created_at TIMESTAMP NOT NULL,
    updated_at TIMESTAMP NOT NULL
);

CREATE TABLE product.quality_rules_versions (
    id UUID PRIMARY KEY,
    parameter_id UUID REFERENCES product.parameters(id),
    version INT NOT NULL,
    rule_type VARCHAR(20) NOT NULL,
    min_value DECIMAL,
    max_value DECIMAL,
    expected_value DECIMAL,
    tolerance DECIMAL,
    allowed_values JSONB,
    valid_from TIMESTAMP NOT NULL,
    valid_to TIMESTAMP,
    created_at TIMESTAMP NOT NULL,
    UNIQUE(parameter_id, version)
);

ALTER TABLE product.parameters 
    ADD CONSTRAINT fk_current_rule_version 
    FOREIGN KEY (current_rule_version_id) 
    REFERENCES product.quality_rules_versions(id);
```

### 7.2 Equipment Schema (`equipment`)

```sql
CREATE SCHEMA equipment;

CREATE TABLE equipment.equipment (
    id UUID PRIMARY KEY,
    identifier VARCHAR(100) UNIQUE NOT NULL,
    name VARCHAR(255) NOT NULL,
    type VARCHAR(50) NOT NULL,
    location VARCHAR(255),
    status VARCHAR(50) NOT NULL DEFAULT 'Operational',
    consecutive_failure_count INT DEFAULT 0,
    calibration_valid_until TIMESTAMP,
    created_at TIMESTAMP NOT NULL,
    updated_at TIMESTAMP NOT NULL
);

CREATE TABLE equipment.calibration_records (
    id UUID PRIMARY KEY,
    equipment_id UUID REFERENCES equipment.equipment(id),
    calibrated_at TIMESTAMP NOT NULL,
    calibrated_by VARCHAR(255) NOT NULL,
    valid_until TIMESTAMP NOT NULL,
    certificate_reference VARCHAR(255),
    notes TEXT,
    created_at TIMESTAMP NOT NULL
);

CREATE TABLE equipment.maintenance_events (
    id UUID PRIMARY KEY,
    equipment_id UUID REFERENCES equipment.equipment(id),
    type VARCHAR(50) NOT NULL,
    started_at TIMESTAMP NOT NULL,
    completed_at TIMESTAMP,
    performed_by VARCHAR(255) NOT NULL,
    description TEXT NOT NULL,
    notes TEXT,
    created_at TIMESTAMP NOT NULL
);

CREATE INDEX idx_equipment_status ON equipment.equipment(status);
CREATE INDEX idx_equipment_calibration ON equipment.equipment(calibration_valid_until);
CREATE INDEX idx_calibration_equipment ON equipment.calibration_records(equipment_id);
CREATE INDEX idx_maintenance_equipment ON equipment.maintenance_events(equipment_id);
```

### 7.3 Inspection Schema (`inspection`)

```sql
CREATE SCHEMA inspection;

CREATE TABLE inspection.inspections (
    id UUID PRIMARY KEY,
    product_id UUID NOT NULL,
    equipment_id UUID,
    status VARCHAR(20) NOT NULL,
    rejection_reason TEXT,
    source_type VARCHAR(50) NOT NULL,
    source_identifier VARCHAR(255) NOT NULL,
    source_name VARCHAR(255),
    inspected_at TIMESTAMP NOT NULL,
    created_at TIMESTAMP NOT NULL,
    evaluated_at TIMESTAMP,
    evaluation_error TEXT,
    notes TEXT
);

CREATE TABLE inspection.measurements (
    id UUID PRIMARY KEY,
    inspection_id UUID REFERENCES inspection.inspections(id),
    parameter_id UUID NOT NULL,
    parameter_name VARCHAR(255) NOT NULL,
    measured_value VARCHAR(255) NOT NULL,
    rule_version_id UUID,
    is_within_spec BOOLEAN,
    deviation_note TEXT
);

-- Local caches
CREATE TABLE inspection.quality_rules_cache (
    product_id UUID NOT NULL,
    parameter_id UUID NOT NULL,
    rule_version_id UUID NOT NULL,
    rule_type VARCHAR(20) NOT NULL,
    min_value DECIMAL,
    max_value DECIMAL,
    expected_value DECIMAL,
    tolerance DECIMAL,
    allowed_values JSONB,
    synced_at TIMESTAMP NOT NULL,
    version INT NOT NULL,
    PRIMARY KEY (product_id, parameter_id)
);

CREATE TABLE inspection.equipment_status_cache (
    equipment_id UUID PRIMARY KEY,
    identifier VARCHAR(100) NOT NULL,
    status VARCHAR(50) NOT NULL,
    calibration_valid_until TIMESTAMP,
    synced_at TIMESTAMP NOT NULL,
    version INT NOT NULL
);

CREATE INDEX idx_inspections_product_id ON inspection.inspections(product_id);
CREATE INDEX idx_inspections_equipment_id ON inspection.inspections(equipment_id);
CREATE INDEX idx_inspections_status ON inspection.inspections(status);
CREATE INDEX idx_inspections_inspected_at ON inspection.inspections(inspected_at);
```

### 7.4 NCR Schema (`ncr`)

```sql
CREATE SCHEMA ncr;

CREATE TABLE ncr.non_conformance_reports (
    id UUID PRIMARY KEY,
    inspection_id UUID NOT NULL,
    product_id UUID NOT NULL,
    status VARCHAR(50) NOT NULL,
    assigned_to VARCHAR(255),
    root_cause TEXT,
    root_cause_category VARCHAR(50),
    disposition VARCHAR(50),
    disposition_approved_by VARCHAR(255),
    disposition_approved_at TIMESTAMP,
    re_inspection_id UUID,
    created_at TIMESTAMP NOT NULL,
    updated_at TIMESTAMP NOT NULL,
    closed_at TIMESTAMP,
    closed_by VARCHAR(255),
    notes TEXT
);

CREATE TABLE ncr.corrective_actions (
    id UUID PRIMARY KEY,
    ncr_id UUID REFERENCES ncr.non_conformance_reports(id),
    description TEXT NOT NULL,
    type VARCHAR(50) NOT NULL,
    status VARCHAR(50) NOT NULL,
    assigned_to VARCHAR(255) NOT NULL,
    due_date TIMESTAMP,
    completed_at TIMESTAMP,
    notes TEXT,
    created_at TIMESTAMP NOT NULL,
    updated_at TIMESTAMP NOT NULL
);

CREATE INDEX idx_ncr_status ON ncr.non_conformance_reports(status);
CREATE INDEX idx_ncr_inspection ON ncr.non_conformance_reports(inspection_id);
CREATE INDEX idx_ncr_product ON ncr.non_conformance_reports(product_id);
CREATE INDEX idx_ncr_root_cause_category ON ncr.non_conformance_reports(root_cause_category);
CREATE INDEX idx_corrective_actions_ncr ON ncr.corrective_actions(ncr_id);
```

---

## 8. Quality Evaluation Logic

### 8.1 Core Principle: Save First, Validate, Evaluate

1. Receive inspection submission
2. **Validate equipment** (for automated sources) using local cache
3. If equipment invalid, **reject** with reason
4. If valid, **save** inspection with status = Pending
5. **Evaluate** against quality rules from local cache
6. **Publish** result events

### 8.2 Evaluation Flow

```
┌─────────┐      POST /api/inspections       ┌─────────────────────────────────────┐
│  Client │ ─────────────────────────────────►│         Inspection Service          │
└─────────┘                                   │                                     │
                                              │  1. Check equipment status (cache)  │
                                              │     ├─ Invalid → 400 Rejected       │
                                              │     └─ Valid → Continue             │
                                              │                                     │
                                              │  2. Save inspection (Pending)       │
                                              │                                     │
                                              │  3. Evaluate against rules (cache)  │
                                              │                                     │
                                              │  4. Update status (Passed/Failed)   │
                                              │                                     │
                                              │  5. Publish events                  │
                                              │     ├─ InspectionCompleted → Equip  │
                                              │     └─ InspectionFailed → NCR       │
                                              │                                     │
┌─────────┐      200 OK / 400 Rejected       │  6. Return result                   │
│  Client │ ◄─────────────────────────────────│                                     │
└─────────┘                                   └─────────────────────────────────────┘
```

### 8.3 Equipment Validation Logic

```
IF source.type IN (CNC, VisualSystem):
    equipment = EquipmentStatusCache.Get(source.identifier)
    
    IF equipment IS NULL:
        REJECT "Unknown equipment"
    
    IF equipment.status != Operational:
        REJECT "Equipment not operational (status: {status})"
    
    IF equipment.calibrationValidUntil < NOW():
        REJECT "Equipment calibration expired"
    
    PROCEED with inspection
ELSE:
    # Manual inspection - no equipment validation
    PROCEED with inspection
```

### 8.4 Measurement Evaluation Logic

```
FOR each measurement in inspection:
    rule = QualityRulesCache.Get(productId, measurement.parameterId)
    
    IF rule IS NULL:
        measurement.isWithinSpec = NULL
        measurement.deviationNote = "Rule not found in cache"
        CONTINUE
    
    measurement.ruleVersionId = rule.ruleVersionId
    
    SWITCH rule.ruleType:
        CASE Range:
            result = rule.minValue <= value <= rule.maxValue
        CASE Exact:
            result = value == rule.expectedValue
        CASE Minimum:
            result = value >= rule.minValue
        CASE Maximum:
            result = value <= rule.maxValue
        CASE Tolerance:
            result = |value - rule.expectedValue| <= rule.tolerance
        CASE AllowedValues:
            result = value IN rule.allowedValues
    
    measurement.isWithinSpec = result
    IF NOT result:
        measurement.deviationNote = "Measured {value}, expected {rule details}"

inspection.status = ALL(measurements.isWithinSpec) ? Passed : Failed
```

---

## 9. NCR Workflow

### 9.1 State Machine

```
                                    ┌─────────────────┐
                InspectionFailed    │                 │
                ────────────────────►      Open       │
                                    │                 │
                                    └────────┬────────┘
                                             │ AssignInvestigator
                                             ▼
                                    ┌─────────────────┐
                                    │     Under       │
                                    │  Investigation  │
                                    └────────┬────────┘
                                             │ RecordRootCause
                                             ▼
                                    ┌─────────────────┐
                                    │   Root Cause    │
                                    │   Identified    │
                                    └────────┬────────┘
                                             │ DecideDisposition
                        ┌────────────────────┼────────────────────┐
                        ▼                    ▼                    ▼
               ┌─────────────┐      ┌─────────────┐      ┌─────────────┐
               │    Scrap    │      │   Rework    │      │  UseAsIs    │
               └──────┬──────┘      └──────┬──────┘      └──────┬──────┘
                      │                    │                    │
                      │                    │                    ▼
                      │                    │            ┌─────────────┐
                      │                    │            │  Awaiting   │
                      │                    │            │  Approval   │
                      │                    │            └──────┬──────┘
                      │                    │                   │ ApproveDisposition
                      │                    ▼                   ▼
                      │           ┌─────────────────┐ ◄────────┘
                      │           │ Action Required │
                      │           └────────┬────────┘
                      │                    │ DefineCorrectiveAction
                      │                    ▼
                      │           ┌─────────────────┐
                      │           │Action InProgress│
                      │           └────────┬────────┘
                      │                    │ ImplementAction
                      │                    ▼
                      │           ┌─────────────────┐
                      │           │  Verification   │
                      │           │   Required      │◄──── ReInspection
                      │           └────────┬────────┘
                      │                    │ InspectionPassed
                      │                    ▼
                      └──────────►┌─────────────────┐
                                  │     Closed      │
                                  └─────────────────┘
```

### 9.2 Transition Rules

| From State | To State | Command/Event | Validation |
|------------|----------|---------------|------------|
| - | Open | InspectionFailed | - |
| Open | UnderInvestigation | AssignInvestigator | assignedTo required |
| UnderInvestigation | RootCauseIdentified | RecordRootCause | rootCause required |
| RootCauseIdentified | DispositionDecided | DecideDisposition | disposition required |
| DispositionDecided (UseAsIs) | AwaitingApproval | - | auto-transition |
| AwaitingApproval | DispositionDecided | ApproveDisposition | approvedBy required |
| DispositionDecided | ActionRequired | DefineCorrectiveAction | - |
| ActionRequired | ActionInProgress | - | auto when action defined |
| ActionInProgress | VerificationRequired | ImplementAction | - |
| VerificationRequired | Closed | InspectionPassed | verification inspection passed |
| DispositionDecided (Scrap) | Closed | CloseNCR | - |

---

## 10. Event Storming Guidance

### 10.1 Key Domain Events

**Product Service:**
- ProductCreated, ProductUpdated, ProductDeleted
- ParameterAdded
- QualityRuleCreated, QualityRuleUpdated, QualityRuleDeleted
- ProductScraped

**Equipment Service:**
- EquipmentRegistered, EquipmentUpdated, EquipmentDecommissioned
- EquipmentStatusChanged
- CalibrationRecorded, CalibrationExpired, CalibrationInvalidated
- MaintenanceStarted, MaintenanceCompleted
- EquipmentFlagged, EquipmentOperational
- EquipmentInspected

**Inspection Service:**
- InspectionSubmitted, InspectionRejected
- InspectionDataRecorded, InspectionEvaluated
- InspectionPassed, InspectionFailed, InspectionCompleted
- EquipmentChosen, EquipmentApproved, EquipmentRejected
- EvaluationResultRecorded

**Non-Conformance Service:**
- NcrCreated, NcrAssigned
- RootCauseRecorded, SystemicIssueDetected
- DispositionDecided, ApprovalRequested, DispositionApproved
- CorrectiveActionDefined, CorrectiveActionStarted, CorrectiveActionImplemented
- ReInspectionScheduled
- NcrClosed

### 10.2 Commands

**Product Service:**
- CreateProduct, UpdateProduct, DeleteProduct
- AddParameter, UpdateParameter, DeleteParameter
- CreateQualityRule, UpdateQualityRule, DeleteQualityRule

**Equipment Service:**
- RegisterEquipment, UpdateEquipment, DecommissionEquipment
- RecordCalibration, InvalidateCalibration
- StartMaintenance, CompleteMaintenance
- FlagEquipment, MarkAsOperational
- DoPreliminaryInspection

**Inspection Service:**
- SubmitInspection
- ValidateEquipment, EvaluateInspection

**Non-Conformance Service:**
- CreateNcr, AssignInvestigator
- RecordRootCause, DecideDisposition, ApproveDisposition
- DefineCorrectiveAction, StartCorrectiveAction, ImplementCorrectiveAction
- RequestVerification
- CloseNcr
- CloseNCR

### 10.3 Aggregates

- Product (with Parameters and Rules)
- Equipment (with CalibrationRecords and MaintenanceEvents)
- Inspection (with Measurements)
- NonConformanceReport (with CorrectiveActions)
- QualityRulesCache (read model)
- EquipmentStatusCache (read model)

### 10.4 Policies

| Policy | Service | Trigger | Action |
|--------|---------|---------|--------|
| HandleQualityRuleCreated | Inspection | QualityRuleCreated | Add to local rules cache |
| HandleQualityRuleUpdated | Inspection | QualityRuleUpdated | Update local rules cache |
| HandleQualityRuleDeleted | Inspection | QualityRuleDeleted | Remove from local rules cache |
| HandleEquipmentRegistered | Inspection | EquipmentRegistered | Add to local equipment cache |
| HandleEquipmentStatusChanged | Inspection | EquipmentStatusChanged | Update local equipment cache |
| EquipmentAvailabilityPolicy | Equipment | Equipment* events | Publish EquipmentStatusChanged for Inspection cache sync |
| ConsecutiveFailurePolicy | Equipment | InspectionCompleted | Track failures, flag equipment if threshold exceeded (default=5) |
| CalibrationExpiryPolicy | Equipment | Daily schedule | Check for expired calibrations, publish CalibrationExpired |
| ResolutionPolicy | Equipment | Various | Handle equipment resolution logic |
| InspectionFailedConsumer | NCR | InspectionFailed | Create new NCR |
| InspectionPassedConsumer | NCR | InspectionPassed | If awaiting verification, record and allow closure |
| InspectionSubmittedConsumer | NCR | InspectionSubmitted | Track inspection submission |

---

## 11. Out of Scope (Explicit Exclusions)

The following are intentionally excluded to keep the project appropriately scoped:

- Frontend/UI implementation
- User authentication and authorization (assume trusted internal network)
- Notification/alerting system (email, SMS)
- Batch/production run tracking
- Individual product unit tracking (serial numbers)
- Complex analytics/ML-based quality prediction
- API Gateway / Load Balancer
- Full CQRS with separate read/write databases
- Event sourcing (using traditional CRUD with event publishing)

---

## 12. Project Structure (Recommended)

```
quality-control-system/
├── docker-compose.yml
├── QualityControlSystem.sln
├── src/
│   ├── Shared/
│   │   └── Shared.Contracts/       # Events, DTOs, Enums
│   ├── ProductService/
│   │   └── ProductService.Api/
│   │       ├── Features/           # Vertical Slices (Products, Parameters, Rules)
│   │       ├── Domain/Entities/
│   │       └── Infrastructure/
│   ├── EquipmentService/
│   │   └── EquipmentService.Api/
│   │       ├── Features/
│   │       ├── Domain/
│   │       └── Infrastructure/
│   ├── InspectionService/
│   │   └── InspectionService.Api/
│   │       ├── Features/
│   │       ├── Domain/
│   │       └── Infrastructure/
│   └── NonConformanceService/
│       └── NonConformanceService.Api/
│           ├── Features/
│           ├── Domain/
│           └── Infrastructure/
├── docs/
│   ├── adr/                        # Architecture Decision Records
│   └── event-storming.png
├── scripts/
│   └── init-db.sql
└── tests/
    ├── Shared/Tests.Shared/        # Shared fixtures and builders
    ├── Unit/                       # Unit tests per service
    ├── Integration/                # Integration tests per service
    └── EndToEnd/                   # Cross-service E2E tests
```

---

## 13. Architectural Decisions

### 13.1 Single Database Instance with Separate Schemas

**Decision:** Use one PostgreSQL instance with four schemas (`product`, `equipment`, `inspection`, `ncr`) instead of separate database instances per service.

**Rationale:**
- Operational simplicity for a 4-service educational project
- Logical isolation preserved via schema separation
- Migration path to separate instances preserved if needed

### 13.2 Event-Driven Integration (No Synchronous Inter-Service Calls)

**Decision:** Services communicate via domain events published to RabbitMQ. No synchronous REST calls between services.

**Rationale:**
- **Loose coupling:** Services don't depend on availability of other services at request time
- **Resilience:** If Equipment Service is down, Inspection Service still works using cached data
- **Scalability:** Services can be scaled independently
- **Educational value:** Demonstrates event-driven architecture patterns
- **Eventual consistency:** Acceptable trade-off for this domain (quality rules don't change every second)

### 13.3 Local Caches for Cross-Context Data

**Decision:** Inspection Service maintains local caches of quality rules and equipment status, updated via events.

**Rationale:**
- Eliminates synchronous dependencies during inspection processing
- Reduces latency (no network call to fetch rules)
- Improves resilience (works even if Product/Equipment services are temporarily unavailable)
- Accepts eventual consistency (brief delay between rule change and cache update)

### 13.4 NCR State Machine

**Decision:** Non-Conformance Reports follow a strict state machine with validated transitions.

**Rationale:**
- Ensures business rules are enforced (can't close without disposition)
- Provides clear audit trail of NCR lifecycle
- Enables workflow automation (auto-transitions, policies)
- Aligns with ISO 9001 quality management requirements

### 13.5 Equipment Validation at Ingestion

**Decision:** Validate equipment status before accepting automated inspection data.

**Rationale:**
- Prevents recording measurements from potentially inaccurate equipment
- Provides immediate feedback to automated systems
- Maintains data integrity (all recorded inspections used valid equipment)
- Supports traceability requirements (equipment validity at time of inspection)

---

## 14. Summary

| Aspect | Decision |
|--------|----------|
| Services | 4 (Product, Equipment, Inspection, Non-Conformance) |
| Communication | Event-driven via RabbitMQ |
| Database | PostgreSQL (single instance, four schemas) |
| Data Access | Each service accesses only its own schema |
| Cross-Service Data | Local caches updated via events |
| Language | C# / .NET 10 |
| Equipment Validation | Before inspection data recording |
| Quality Evaluation | Against locally cached rules |
| NCR Workflow | State machine with validated transitions |

---

*Document prepared for Software Architectures course project. Last updated: February 2026*
