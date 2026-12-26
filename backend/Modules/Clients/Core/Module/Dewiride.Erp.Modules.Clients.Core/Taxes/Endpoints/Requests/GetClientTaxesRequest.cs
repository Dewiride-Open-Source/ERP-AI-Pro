using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using Dewiride.Erp.Modules.Clients.Core.Taxes.Application;
using Microsoft.AspNetCore.Mvc;

namespace Dewiride.Erp.Modules.Clients.Core.Taxes.Endpoints.Requests;

public sealed record GetClientTaxesRequest(
    [property: FromQuery(Name = "on")]
    [property: Description("Date of the invoice or the payment, as yyyy-MM-dd; absent answers for today in India.")]
    [property: Range(typeof(DateOnly), TaxDateLimits.First, TaxDateLimits.Last, ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true)]
    DateOnly? On);
