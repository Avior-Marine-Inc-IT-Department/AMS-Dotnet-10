# Architecture document maintenance

[Architecture index](../architecture.md)

## 14. Maintaining this document

The architecture document is the approved developer guide for NEW AMS and is maintained alongside the application source. Apply the controlled flexibility policy in [Section 1](01-purpose-and-context.md#13-architectural-authority) when proposing architectural changes.

### 14.1 Documentation ownership

| Responsibility | Owner |
| --- | --- |
| Architecture oversight and approval of significant changes | Project lead |
| Module requirements, workflows, implementation status and technical references | Developers responsible for the affected module |
| Schema, migrations and data dictionary | Developers implementing the database change, with the relevant owner and project lead review |
| Review of documentation accuracy and architectural compliance | Pull request author and project lead |

### 14.2 Maintenance through pull requests

Include relevant documentation updates in the same pull request as the implementation that affects them. Update the architecture when a change affects project boundaries, approved technologies, dependency rules, authentication, authorization, persistence, deployment or background processing. Update module guides for new or changed business behavior, and database documentation for schema or data-meaning changes.

Maintain clear labels for implemented capabilities, approved future direction and pending requirements. For significant architectural decisions, record the context, selected approach, technical justification, alternatives considered where relevant, implications and project lead approval. Keep longer decisions in a dedicated architecture note where needed and link it from the affected section.

Complete the Documentation section of the pull request description. If documentation is unaffected, record the reason. The [documentation reminder workflow](../engineering/ci.md#documentation-reminder) assists reviewers by flagging possible application changes without documentation updates. It is advisory; the author and reviewer remain responsible for ensuring the documentation is relevant and sufficient. Follow the [contribution guide](../../CONTRIBUTING.md) for review and approval.

### 14.3 Version history

Maintain the architecture document version in the [architecture index](../architecture.md) and a concise change history here. Advance the document version when an approved revision changes the architectural baseline or introduces material guidance. Repository history records detailed edits. The architecture document version is separate from application release versions.

| Version | Description |
| --- | --- |
| 0.1 | Initial repository-based architecture draft, incorporating the known deployment context and planned scheduled processing |
| 1.0 | All 14 sections reviewed and approved. Establishes the developer architecture, module and database documentation standards, security, deployment, testing, future development direction and maintenance process. Pending implementation and operational decisions remain explicitly identified. |
