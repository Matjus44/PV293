# ADR-0004: Use Vertical Slices Architecture

## Status
Accepted

## Context
We need to organize code within each microservice. Common options:
1. **Clean Architecture** - Separate Domain, Application, Infrastructure layers
2. **Vertical Slices** - Organize by feature, each slice contains all its layers
3. **Simple/Flat** - All code in one project organized by folders

## Decision
We will use Vertical Slices architecture within each service. Code will be organized by feature:

```
ProductService.Api/
├── Features/
│   ├── CreateProduct/
│   │   ├── CreateProductEndpoint.cs
│   │   ├── CreateProductHandler.cs
│   │   └── CreateProductRequest.cs
│   └── UpdateQualityRule/
│       └── ...
├── Domain/
│   └── Entities/
└── Infrastructure/
    └── ProductDbContext.cs
```

## Consequences

**Benefits:**
- High cohesion - all code for a feature is in one place
- Easy to navigate - find everything related to "CreateProduct" in one folder
- Minimal ceremony - no need for multiple projects per service
- Good for small services with 5-10 handlers each
- Changes to one feature don't affect others

**Drawbacks:**
- Less enforced separation between layers
- May lead to code duplication across features
- Can become messy if slices grow too large

**Mitigations:**
- Keep domain entities in a shared Domain folder
- Extract common infrastructure (DbContext) to Infrastructure folder
- Keep slices focused - if a feature grows, split it
