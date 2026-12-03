using PsVTBOutService.Models.Common;
using PsVTBOutService.Services.JsonConverters;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace PsVTBOutService.Models.Search;

public sealed class SearchRequest
{
    [Required]
    [JsonPropertyName("recipient")]
    public Recipient Recipient { get; init; } = new();

    [Required]
    [JsonPropertyName("sender")]
    public Sender Sender { get; init; } = new();

    [Required]
    [JsonPropertyName("serviceId")]
    public string ServiceId { get; init; } = string.Empty;

    [Required]
    [JsonPropertyName("transferOperationId")]
    public Guid TransferOperationId { get; init; }
}

public sealed class Recipient
{
    [Required]
    public string Number { get; init; } = string.Empty;

    [JsonPropertyName("firstName")]
    public string? FirstName { get; init; }

    [JsonPropertyName("middleName")]
    public string? MiddleName { get; init; }

    [JsonPropertyName("lastName")]
    public string? LastName { get; init; }
}



public sealed class Sender
{
    [Required]
    [JsonPropertyName("firstName")]
    public string FirstName { get; init; } = string.Empty;

    [JsonPropertyName("middleName")]
    public string? MiddleName { get; init; }

    [Required]
    [JsonPropertyName("lastName")]
    public string LastName { get; init; } = string.Empty;

    [Required]
    [JsonPropertyName("fullName")]
    public string FullName { get; init; } = string.Empty;

    [Required]
    [AllowedValues("MALE", "FEMALE")]
    public string Gender { get; init; } = "MALE";

    [Required]
    public DateOnly Birthday { get; init; }

    [Required]
    [JsonPropertyName("countryOfCitizenship")]
    public string CountryOfCitizenship { get; init; } = string.Empty;

    [Required]
    [JsonPropertyName("countryOfResidence")]
    public string CountryOfResidence { get; init; } = string.Empty;

    [JsonPropertyName("birthPlace")]
    public string? BirthPlace { get; init; }

    [Required]
    [JsonPropertyName("taxNumber")]
    public string TaxNumber { get; init; } = string.Empty;

    [Required]
    public DocumentData Documents { get; init; } = new();

    [Required]
    public Address Address { get; init; } = new();

    [Required]
    public Identifier Identifier { get; init; } = new();

}

public sealed class DocumentData
{
    [Required]
    [AllowedValues("PASSPORT_RU", "PASSPORT_FOREIGN")]
    public string Type { get; init; } = "PASSPORT_RU";

    [JsonPropertyName("passportRu")]
    public PassportRu? PassportRu { get; init; }

    [JsonPropertyName("passportForeign")]
    public PassportForeign? PassportForeign { get; init; }
}

public sealed class PassportRu
{
    [Required]
    [JsonPropertyName("countryCode")]
    public string CountryCode { get; init; } = string.Empty;

    [Required]
    [JsonPropertyName("series")]
    public string Series { get; init; } = string.Empty;

    [Required]
    [JsonPropertyName("number")]
    public string Number { get; init; } = string.Empty;

    [Required]
    [JsonPropertyName("issuer")]
    public string Issuer { get; init; } = string.Empty;

    [Required]
    [JsonPropertyName("issuerCode")]
    public string IssuerCode { get; init; } = string.Empty;

    [Required]
    [JsonPropertyName("issuerDate")]
    public DateOnly IssueDate { get; init; }
}

public sealed class PassportForeign
{
    [Required]

    [JsonPropertyName("countryCode")]
    public string CountryCode { get; init; } = string.Empty;

    [JsonPropertyName("series")]
    public string? Series { get; init; }

    [Required]
    [JsonPropertyName("number")]
    public string Number { get; init; } = string.Empty;

    [Required]

    [JsonPropertyName("issuer")]
    public string Issuer { get; init; } = string.Empty;

    [Required]

    [JsonPropertyName("issuerDate")]
    public DateOnly IssueDate { get; init; }

    [Required]
    [JsonPropertyName("expiryDate")]
    public DateOnly ExpiryDate { get; init; }
}

public sealed class Address
{
    [Required]
    [JsonPropertyName("countryCode")]
    public string CountryCode { get; init; } = string.Empty;

    public string? Region { get; init; }

    public string? City { get; init; }

    public string? Street { get; init; }

    public string? Building { get; init; }

    public string? Apartment { get; init; }

    [Required]
    [JsonPropertyName("fullAddressFreeFormat")]
    public string FullAddressFreeFormat { get; init; } = string.Empty;
}

public sealed class Identifier
{
    [Required] public string Account { get; init; } = string.Empty;

    [Required] public string Phone { get; init; } = string.Empty;

    public string? Card { get; init; }
}

public sealed class SearchResponse
{
    public SearchRecipient? Recipient { get; init; }
    public TransferRate Transfer { get; init; } = new();
    public TransferLimits Limits { get; init; } = new();

    [JsonPropertyName("transferOperationId")]
    public Guid TransferOperationId { get; init; }

    [JsonPropertyName("vtbOperationId")]
    public string VtbOperationId { get; init; } = string.Empty;
}

public sealed class SearchRecipient
{
    [JsonPropertyName("fullName")]
    public string? FullName { get; init; }
    public List<RecipientIdentifier> Identifiers { get; init; } = [];
}

public sealed class RecipientIdentifier
{
    public string? Number { get; init; }

    [JsonPropertyName("numberType")]
    public string? NumberType { get; init; }
}

public sealed class TransferRate
{
    [JsonPropertyName("minRate")]
    public decimal MinRate { get; init; }
    public string Currencies { get; init; } = string.Empty;
    public int Scale { get; init; }
}

public sealed class TransferLimits
{
    [JsonPropertyName("minAmount")]
    [JsonConverter(typeof(TwoDecimalPlacesConverter))]
    public decimal MinAmount { get; init; }
    [JsonConverter(typeof(TwoDecimalPlacesConverter))]

    [JsonPropertyName("maxAmount")]
    public decimal MaxAmount { get; init; }

    [JsonPropertyName("minAmountCurrency")]
    public string MinAmountCurrency { get; init; } = string.Empty;

    [JsonPropertyName("maxAmountCurrency")]
    public string MaxAmountCurrency { get; init; } = string.Empty;
}
