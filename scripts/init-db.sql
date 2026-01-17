-- Quality Control System - Database Schema Initialization
-- Creates separate schemas for each bounded context

-- Product Service Schema
CREATE SCHEMA IF NOT EXISTS product;
COMMENT ON SCHEMA product IS 'Product Service - Product definitions, parameters, quality rules';

-- Equipment Service Schema
CREATE SCHEMA IF NOT EXISTS equipment;
COMMENT ON SCHEMA equipment IS 'Equipment Service - Inspection equipment registry, calibration, maintenance';

-- Inspection Service Schema
CREATE SCHEMA IF NOT EXISTS inspection;
COMMENT ON SCHEMA inspection IS 'Inspection Service - Inspection data ingestion, evaluation, caches';

-- Non-Conformance Service Schema
CREATE SCHEMA IF NOT EXISTS ncr;
COMMENT ON SCHEMA ncr IS 'Non-Conformance Service - NCR lifecycle management, corrective actions';

-- Grant usage on schemas to postgres user (for EF Core migrations)
GRANT ALL ON SCHEMA product TO postgres;
GRANT ALL ON SCHEMA equipment TO postgres;
GRANT ALL ON SCHEMA inspection TO postgres;
GRANT ALL ON SCHEMA ncr TO postgres;

-- Log initialization
DO $$
BEGIN
    RAISE NOTICE 'Quality Control System database initialized with schemas: product, equipment, inspection, ncr';
END $$;
