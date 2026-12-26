using Dewiride.Erp.BuildingBlocks.Kernel.Monetary;

namespace Dewiride.Erp.Modules.Clients.Core.Contracts.Taxes;

public sealed record TaxDeductionLimit(TaxDeductionLimitMeasure Measure, Money Amount);
