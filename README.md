# Google Wallet Loyalty Card Maker

## Installation:
`dotnet add package GoogleLoyaltyCardMaker`

### Summary:
The project contains a `IGoogleWalletService` which provides an interface to the Google Wallet API.

## Prerequisites:

### Setup - Google Cloud Platform (Developers)
**Setup**
1) Create or login to a Google Cloud Platform account.
2) Navigate to "IAM & Admin".
3) Create a project.
4) Navigate to credentials and create a service account.
5) Create a new key for the service account (JSON format).

**Note**: The private key is the only private key for that service account so keep it safe.

Google Cloud Platform is now setup!

### Setup - Google Wallet Console (Users & Developers)
**Setup**
1) Enable the Google Wallet API.
2) Add the service account to the Google Wallet Console through an invite.

## Usage:

### Suffixes
The `classSuffix` and `objectId` are used to identify the class and object respectively, therefore must be unique. The `issuerId` is the ID of the issuer.


### Registering the Service

```csharp
    <IGoogleWalletService, GoogleWalletService>()
```
The service must first be registered and used through dependency injection

### Authentication:
To use any features of the application, you must first authenticate by passing the path
of the JSON file containing the private key of the service account.

```csharp
walletService
  .Authenticate("path/to/json/file.json");
```

### Creating a pass:
To create a pass, you must first create a `LoyaltyClass` which is considered
a template for the pass.

```csharp
var loyaltyClass = new LoyaltyClass()
{
    Id = "1234567890",
    IssuerName = "Google",
    ProgramName = "Loyalty Program",
    ProgramLogo = new Image()
    {
        SourceUri = "https://example.com/logo.png"
    },
    ReviewStatus = "underReview",
    TextModulesData = new List<TextModuleData>()
    {
        new TextModuleData()
        {
            Header = "Terms and Conditions",
            Body = "Terms and conditions apply."
        }
    }
};
```

Then you can create a pass using the `CreateLoyaltyClass` method.

```csharp
await walletService.CreateClass(issuerId, classSuffix, loyaltyClass, cancellationToken);
```

Then a `LoyaltyObject` can be created which is considered an instance of the class.

```csharp
LoyaltyObject loyaltyObject = new LoyaltyObject
{
  Id = $"{issuerId}.{objectId }",
  ClassId = $"{issuerId}.{classid}",
  State = "ACTIVE",
  HeroImage = new Image
  {
    SourceUri = new ImageUri
    {
      Uri = "https://blogger.googleusercontent.com/img/b/R29vZ2xl/AVvXsEiC81W9tS5wV3wEzUf-tJpmnuD2iwGg67VKK1Lg8zCejQqSoBTY9G1AhKW-lC220PAVtqAnV3ytdnsSmebE0OPx1lpoqTNhjTZ_cqddtx44MIHLQrSJ_bA9qdVx41V2YsDsgEWNkEJn8EhPMfL1aP9DlbAH4RYWRFQLENz7iidKugj9sxKJmequ6fJKZk8m/s1200/Logo%201200%20x%20300.png"
    },
    ContentDescription = new LocalizedString
    {
      DefaultValue = new TranslatedString
      {
        Language = "en-US",
        Value = "Hero image description"
      }
    }
  },
  TextModulesData = new List<TextModuleData>
  {
    new TextModuleData
    {
      Header = "Text module header",
      Body = "Text module body",
      Id = "TEXT_MODULE_ID"
    }
  },
  LinksModuleData = new LinksModuleData
  {
    Uris = new List<Google.Apis.Walletobjects.v1.Data.Uri>
    {
      new Google.Apis.Walletobjects.v1.Data.Uri
      {
        UriValue = "http://maps.google.com/",
        Description = "Link module URI description",
        Id = "LINK_MODULE_URI_ID"
      },
      new Google.Apis.Walletobjects.v1.Data.Uri
      {
        UriValue = "tel:6505555555",
        Description = "Link module tel description",
        Id = "LINK_MODULE_TEL_ID"
      }
    }
  },
  ImageModulesData = new List<ImageModuleData>
  {
    new ImageModuleData
    {
      MainImage = new Image
      {
        SourceUri = new ImageUri
        {
          Uri = "https://blogger.googleusercontent.com/img/b/R29vZ2xl/AVvXsEiC81W9tS5wV3wEzUf-tJpmnuD2iwGg67VKK1Lg8zCejQqSoBTY9G1AhKW-lC220PAVtqAnV3ytdnsSmebE0OPx1lpoqTNhjTZ_cqddtx44MIHLQrSJ_bA9qdVx41V2YsDsgEWNkEJn8EhPMfL1aP9DlbAH4RYWRFQLENz7iidKugj9sxKJmequ6fJKZk8m/s1200/Logo%201200%20x%20300.png"
        },
        ContentDescription = new LocalizedString
        {
          DefaultValue = new TranslatedString
          {
            Language = "en-US",
            Value = "Image module description"
          }
        }
      },
      Id = "IMAGE_MODULE_ID"
    }
  },
  Barcode = new Barcode
  {
    Type = "QR_CODE",
    Value = "QR code"
  },
  Locations = new List<LatLongPoint>
  {
    new LatLongPoint
    {
      Latitude = 37.424015499999996,
      Longitude = -122.09259560000001
    }
  },
  AccountId = $"{Guid.NewGuid().ToString()}",
  AccountName = "Held Scottingdale",
  LoyaltyPoints = new LoyaltyPoints
  {
    Label = "Minutes",
    Balance = new LoyaltyPointsBalance
    {
      Int__ = 20
    }
  }
};
```

Then you can create a pass using the `CreateLoyaltyObject` method.

```csharp
await walletService.CreateObject(issuerId, classSuffix, loyaltyObject, cancellationToken);
```

### Getting a pass:
To get an existing pass you can use the `GetLoyaltyItem` method.

### Updating a pass:
Both the class and object can be updated using the `UpdateLoyaltyClass` and `UpdateLoyaltyObject` methods.

### Marking a pass as expired:
To mark a pass as expired, you can use the `ExpireLoyaltyObject` method.

### Adding a pass to Google wallet:
To add a pass, you must first have a created class and object.

You can then use the `CreateLinkForObject` method to obtain a link to the pass.

```csharp
Uri uri = await walletService.CreateLinkForObject(issuerId, classSuffix, objectSuffix, cancellationToken);
```

The link can then be used to add the pass to Google Wallet.