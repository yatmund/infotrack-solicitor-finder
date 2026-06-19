-- InfoTrack Solicitor Finder — PostgreSQL schema (reference)
--
-- The application creates this schema automatically on startup via EF Core's
-- EnsureCreated(), so you do NOT normally need to run this by hand. It is provided
-- for reference and for manual/CI provisioning. Column identifiers are quoted because
-- EF Core maps them from the (PascalCase) entity property names.
--
-- Target: PostgreSQL 18 with the pgvector extension (image: pgvector/pgvector:pg18). No seed data
-- is required — the default search locations are application constants, and all rows are produced
-- by running searches.

-- Required for the semantic-search embedding column / index below.
CREATE EXTENSION IF NOT EXISTS vector;

-- Firms are stored once and kept current via upsert (unique by location + name). "FirstSeenAt"
-- flags newly-appearing leads; there is no per-run snapshot table.
CREATE TABLE IF NOT EXISTS "solicitors" (
    "Id"             uuid                    NOT NULL,
    "Name"           character varying(512)  NOT NULL,
    "Location"       character varying(256)  NOT NULL,
    "Address"        character varying(1024),
    "PhoneNumber"    character varying(64),
    "Website"        character varying(1024),
    "ProfilePath"    character varying(1024),
    "Description"    text,
    "Stars"          double precision,
    "ReviewCount"    integer,
    "QualityMarks"   text[]                   NOT NULL,
    "Embedding"      vector(384),
    "IndexedAt"      timestamp with time zone,
    "FirstSeenAt"    timestamp with time zone NOT NULL,
    "LastSeenAt"     timestamp with time zone NOT NULL,
    CONSTRAINT "PK_solicitors" PRIMARY KEY ("Id")
);

-- Upsert key (also serves location lookups, since Location is the leading column).
CREATE UNIQUE INDEX IF NOT EXISTS "IX_solicitors_Location_Name" ON "solicitors" ("Location", "Name");

-- Approximate nearest-neighbour index for cosine-distance semantic search.
CREATE INDEX IF NOT EXISTS "IX_solicitors_Embedding"
    ON "solicitors" USING hnsw ("Embedding" vector_cosine_ops);
