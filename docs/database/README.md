# AMS database documentation

[Developer documentation index](../README.md) · [Data architecture](../architecture/03-data-architecture.md)

This directory contains the database reference for NEW AMS. The existing OLD AMS SQL Server schema is the compatibility baseline. NEW AMS initially preserves that schema one-to-one and introduces reviewed application-owned extensions when required.

## Documentation topics

| Topic | Contents | Status |
| --- | --- | --- |
| [Schema inventory](schema/README.md) | SQL objects, schema baseline and verification process | Initial repository-based inventory |
| [Relationship diagrams](diagrams/README.md) | Data relationships and physical entity relationship diagrams | Initial logical diagrams |
| [Migrations](migrations/README.md) | Migration standards and application-owned SQL script register | Initial register |
| [Data dictionary](data-dictionary/README.md) | Column meanings, SQL types, constraints and business semantics | Initial repository-based dictionary |

## Evidence and verification

The initial documentation is based on SQL queries and DDL in the current repository. A reference found in application SQL establishes that the code depends on it. An application-owned DDL script establishes its declared schema. Verification against an approved legacy database is required to establish the complete physical schema and current installation state.

Store schema metadata, diagrams and technical explanations in this directory. Keep database credentials, personal crew data, password hashes and production records out of source control. Document business semantics using synthetic examples or field definitions.

## Environments

The server ending in `.100` is the shared test server. The server ending in `.200` is the existing OLD AMS production server. Isolated development databases are the preferred location for experimental schema changes. A complete system cutover is approved; the final NEW AMS production database and technical cutover procedure remain pending.
