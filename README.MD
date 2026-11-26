# AGV.ZXing

ZXingLib is an OutSystems library that provides actions that allow to encode or decode barcodes in different formats. It wraps the [ZXing library](https://github.com/zxing/zxing) (in this case the [.NET port from Michael Jahn](https://github.com/micjahn/ZXing.Net)).

The following barcodes are supported by the decoder: UPC-A, UPC-E, EAN-8, EAN-13, Code 39, Code 93, Code 128, ITF, Codabar, MSI, RSS-14 and RSS Expanded, QR Code, Data Matrix, Aztec, PDF-417, MaxiCode (single barcode only) and IMB. The encoder supports the following formats: UPC-A, EAN-8, EAN-13, Code 39, Code 128, ITF, Codabar, Plessey, MSI, QR Code, PDF-417, Aztec, Data Matrix

Additionally this library also provides accelerators to generate QR Codes encoding different types of content such as WiFi connection credentials, Calendar events, or Contact cards.

## Images

| | Formats |
|-|-|
| Input (images to decode and QR Code overlay images) | PNG, JPEG, GIF, BMP and WebP. Other formats, such as TIFF or TGA, are not supported and make the action fail with an `InvalidDataException`. |
| Output (generated barcodes) | PNG, GIF, WebP, JPG and BMP, selected with the `outputFormat` parameter (not case sensitive; use `JPG`, not `JPEG`). Detection images are always PNG. |

GIF images have at most 256 colors. Barcodes use exactly two colors, so they are not affected, but an image with more colors (for example a QR Code with a colored overlay) is reduced to a fixed palette. Use PNG if the colors matter.

External libraries have a 5.5 MB total input size limit, which applies to the image parameters of all the actions.

## Actions

### Decode

Scans barcode from a given image.

```csharp
Barcode? Decode(byte[] image, string? formatHint = null,
    bool detectionImage = false, string? encoding = null)
```
| Parameter | Description |
|-|-|
| image | Image containing the barcode. Supported formats: PNG, JPEG, GIF, BMP and WebP. |
| formatHint | Optional parameter to indicate what type of barcode to scan the image for, e.g. `QR_CODE`. |
| detectionImage | If true, the returned barcode also includes the original image, as a PNG, with detection marks drawn on the detected barcode. |
| encoding | Specifies what character encoding to use where applicable, e.g. UTF-8, ISO-8859-1. Defaults to UTF-8. |

Return type [`Barcode`](#barcode), or nothing if no barcode is found.

### DecodeMulti

Scans all the barcodes found in an image. MaxiCode is not supported by this action.

```csharp
IEnumerable<Barcode>? DecodeMulti(byte[] image, string? formatHint = null,
    bool detectionImage = false, string? encoding = null)
```
| Parameter | Description |
|-|-|
| image | Image containing the barcodes. Supported formats: PNG, JPEG, GIF, BMP and WebP. |
| formatHint | Optional parameter to indicate what type of barcode to scan the image for, e.g. `QR_CODE`. |
| detectionImage | If true, each returned barcode also includes the original image, as a PNG, with detection marks drawn only on that barcode. |
| encoding | Specifies what character encoding to use where applicable, e.g. UTF-8, ISO-8859-1. Defaults to UTF-8. |

Return type list of [`Barcode`](#barcode), or nothing if no barcode is found.

### Encode

Generates a barcode with the received input data.

```csharp
public byte[] Encode(string contents, string format, 
    int width, int height, int margin,
    bool pureBarcode, bool gS1Format, bool noPadding,
    string? encoding = null, string? ecl = null, int? qRCodeVersion = 0,
    byte[]? overlayImage = null, string? forceShape = "none",
    string outputFormat = "PNG");
```

| Parameter | Description |
|-|-|
| contents | Contents to encode as a barcode. |
| format | Barcode format, e.g. `QR_CODE` or `CODE_128`. Use the [`Encoders`](#encoders) action to get the supported values. |
| width | Width of the barcode image. |
| height | Height of the barcode image. |
| margin | Specifies margin, in pixels, to use when generating the barcode. The meaning can vary by format; for example it controls margin before and after the barcode horizontally for most 1D formats. `EAN_13` and `UPC_A` require a margin of at least 6. |
| pureBarcode | If true, the content string is not written in the output image. Only applies to 1D barcodes; 2D barcodes, such as QR Code, never include the content text. |
| gS1Format | Specifies whether the data should be encoded to the GS1 standard; FNC1 character is added in front of the data. |
| noPadding | Don't add a white area around the generated barcode if the requested size is larger than then barcode. |
| encoding | Specifies what character encoding to use where applicable, e.g. UTF-8, ISO-8859-1 |
| ecl | Specifies what degree of error correction to use, for example in QR Codes. Type depends on the encoder.<br/>For example for QR codes it can be L (~7% correction), M (~15% correction), Q (~25% correction), and H (~30% correction).<br/>For Aztec it is integer representing the minimal percentage of error correction words. Note: an Aztec symbol should have a minimum of 25% EC words.<br/>For PDF417 it is integer between 0 and 8. |
| qRCodeVersion | Specifies the exact version of QR code to be encoded. An integer, range 1 to 40. |
| overlayImage | QR Code only (ignored for other formats). Image drawn at the center of the QR Code with 80% opacity. Supported formats: PNG, JPEG, GIF, BMP and WebP. When `ecl` is set, the overlay is rejected if it covers more than 7% (L), 15% (M), 25% (Q) or 30% (H) of the QR Code. Without `ecl` no check is made, so make sure the QR Code is still readable. |
| forceShape | For Data Matrix barcodes only. Possible values are `none`, `square`, and `rectangle`. Forces the barcode shape to be a square, a rectangle, or doesn't force it. |
| outputFormat | Output image format. Default: PNG. Supported formats: PNG, GIF, WEBP, JPG, BMP (see [Images](#images)). |

The action fails if `EAN_13` or `UPC_A` is requested with a margin smaller than 6, if the output format is not supported, or if the overlay image covers too much of the QR Code for the chosen error correction level.

Return type `byte[]`.

### Encoders

Gets the barcode formats supported by the encoder.

```csharp
public string[] Encoders();
```

Return type `string[]`.

### EncodeCalendarEvent

Generates a barcode with the received calendar event data.

```csharp
public byte[] EncodeCalendarEvent(CalendarEvent calendarEvent, int size, 
                                byte[]? overlayImage = null, string outputFormat = "PNG");
```

| Parameter | Description |
|-|-|
| calendarEvent | Calendar event to encode as a barcode of type [`CalendarEvent`](#calendarevent). |
| size | Width and height, in pixels, of the (square) barcode image. |
| overlayImage | Image drawn at the center of the QR Code with 80% opacity. Supported formats: PNG, JPEG, GIF, BMP and WebP. The size of the overlay is not checked, so make sure the QR Code is still readable. |
| outputFormat | Output image format. Default: PNG. Supported formats: PNG, GIF, WEBP, JPG, BMP (see [Images](#images)). |


Return type `byte[]`.

### EncodeContact

Generates a barcode with the received contact data.

```csharp
public byte[] EncodeContact(Contact contact, bool isMeCard, int size, 
                            byte[]? overlayImage = null, string outputFormat = "PNG");
```

| Parameter | Description |
|-|-|
| contact | Contact to encode as a barcode of type [`Contact`](#contact). |
| isMeCard | Indicates if it uses MECARD format instead of VCARD format. |
| size | Width and height, in pixels, of the (square) barcode image. |
| overlayImage | Image drawn at the center of the QR Code with 80% opacity. Supported formats: PNG, JPEG, GIF, BMP and WebP. The size of the overlay is not checked, so make sure the QR Code is still readable. |
| outputFormat | Output image format. Default: PNG. Supported formats: PNG, GIF, WEBP, JPG, BMP (see [Images](#images)). |

Return type `byte[]`.

### EncodeEmail

Generates a barcode with the received email address.

```csharp
public byte[] EncodeEmail(string email, int size, 
                        byte[]? overlayImage = null, string outputFormat = "PNG");
```

| Parameter | Description |
|-|-|
| email | Email to encode. |
| size | Width and height, in pixels, of the (square) barcode image. |
| overlayImage | Image drawn at the center of the QR Code with 80% opacity. Supported formats: PNG, JPEG, GIF, BMP and WebP. The size of the overlay is not checked, so make sure the QR Code is still readable. |
| outputFormat | Output image format. Default: PNG. Supported formats: PNG, GIF, WEBP, JPG, BMP (see [Images](#images)). |

Return type `byte[]`.

### EncodeLocation

Generates a barcode with the received geo location.

```csharp
public byte[] EncodeLocation(string latitude, string longitude, int size, 
                            byte[]? overlayImage = null, string outputFormat = "PNG");
```

| Parameter | Description |
|-|-|
| latitude | Latitude. |
| longitude | Longitude. |
| size | Width and height, in pixels, of the (square) barcode image. |
| overlayImage | Image drawn at the center of the QR Code with 80% opacity. Supported formats: PNG, JPEG, GIF, BMP and WebP. The size of the overlay is not checked, so make sure the QR Code is still readable. |
| outputFormat | Output image format. Default: PNG. Supported formats: PNG, GIF, WEBP, JPG, BMP (see [Images](#images)). |

Return type `byte[]`.

### EncodePhoneNumber

Generates a barcode with the received phone number.

```csharp
public byte[] EncodePhoneNumber(string phoneNumber, bool isFacetime, int size, 
                                byte[]? overlayImage = null, string outputFormat = "PNG");
```

| Parameter | Description |
|-|-|
| phoneNumber | Phone number to encode. |
| isFacetime | Indicates if it generates a facetime call. |
| size | Width and height, in pixels, of the (square) barcode image. |
| overlayImage | Image drawn at the center of the QR Code with 80% opacity. Supported formats: PNG, JPEG, GIF, BMP and WebP. The size of the overlay is not checked, so make sure the QR Code is still readable. |
| outputFormat | Output image format. Default: PNG. Supported formats: PNG, GIF, WEBP, JPG, BMP (see [Images](#images)). |

Return type `byte[]`.

### EncodeSMS

Generates a barcode with the received SMS content.

```csharp
public byte[] EncodeSMS(string phoneNumber, string message, int size, 
                        byte[]? overlayImage = null, string outputFormat = "PNG");
```

| Parameter | Description |
|-|-|
| phoneNumber | Phone number. |
| message | Message. |
| size | Width and height, in pixels, of the (square) barcode image. |
| overlayImage | Image drawn at the center of the QR Code with 80% opacity. Supported formats: PNG, JPEG, GIF, BMP and WebP. The size of the overlay is not checked, so make sure the QR Code is still readable. |
| outputFormat | Output image format. Default: PNG. Supported formats: PNG, GIF, WEBP, JPG, BMP (see [Images](#images)). |

Return type `byte[]`.


### EncodeWifi

Generates a barcode with the Wifi connection information.

```csharp
public byte[] EncodeWifi(Wifi wifi, int size, 
                        byte[]? overlayImage = null, string outputFormat = "PNG");
```

| Parameter | Description |
|-|-|
| wifi | Wifi data of type [`Wifi`](#wifi). |
| size | Width and height, in pixels, of the (square) barcode image. |
| overlayImage | Image drawn at the center of the QR Code with 80% opacity. Supported formats: PNG, JPEG, GIF, BMP and WebP. The size of the overlay is not checked, so make sure the QR Code is still readable. |
| outputFormat | Output image format. Default: PNG. Supported formats: PNG, GIF, WEBP, JPG, BMP (see [Images](#images)). |

Return type `byte[]`.


## Structures

### Barcode

`AGV.ZXing.Structures.Barcode`

Structure that holds decoded barcodes

| Attribute | Type | Description |
|-|-|-|
| value | `string` | Barcode decoded value |
| rawBytes | `byte[]` | Barcode raw bytes |
| format | `string` | Barcode format |
| metadata | list of [`Metadata`](#metadata) | Metadata associated with the decoded barcode |
| detectedBarcode | `byte[]` | Original image, as a PNG, with marks drawn on the detected barcode. Only set when the detection image was requested and the position of the barcode could be determined. |

### Metadata

`AGV.ZXing.Structures.Metadata`

Barcode metadata

| Attribute | Type | Mandatory | Length | Description |
|-|-|:-:|-:|-|
| key | `string` | :white_check_mark: | 50 | Barcode metadata key |
| value | `string` | | 2000 | Barcode metadata value |

### CalendarEvent

`AGV.ZXing.Structures.CalendarEvent`

Defines a calendar event to be shared as a QR code

| Attribute | Type | Mandatory | Length | Description |
|-|-|:-:|-:|-|
| title | `string` | :white_check_mark: | | Event title. |
| isAllDay | `bool` | :white_check_mark: | | Indicates if it is an all day event or not. |
| startDateTime | `DateTime` | :white_check_mark: | | Event start date. |
| endDateTime | `DateTime` | :white_check_mark: | | Event end date. |
| location | `string` |  | 100 | Event location. |
| description | `string` | | 2000 | Event description. |
| eventClass | `string` | | 20 | Event class, e.g. PUBLIC or PRIVATE. |
| organizer | `string` | | 50 | Event organizer's name. |
| priority | `int` | | | Event priority. Value between 1 and 4 is Low priority, 5 is Medium priority, and between 6 and 9 is High priority. |
| showAsBusy | `bool` | | | Show as busy in calendar. |

### Contact

`AGV.ZXing.Structures.Contact`

Defines a contact to be shared as a QR code.

| Attribute | Type | Mandatory | Length | Description |
|-|-|:-:|-:|-|
| formatedName | `string` | :white_check_mark: | 100 | Formated name. |
| composedName | [`ComposedName`](#composedname) |  |  | Composed name. |
| organization | `string` |  | 50 | Organization. |
| title | `string` |  | 50 | Title. |
| homePhone | `string` |  |  | Home phone number. |
| workPhone | `string` |  |  | Work phone number. |
| mobilePhone | `string` |  |  | Mobile phone number. |
| email | `string` |  |  | Email. |
| address | `string` |  | 100 | Address. |
| website | `string` |  | 100 | Website. |
| notes | `string` |  | 2000 | Notes. |

### ComposedName

Defines a name by its components.


| Attribute | Type | Mandatory | Length | Description |
|-|-|:-:|-:|-|
| firstName | `string` |  | 50 | First name. |
| lastName | `string` |  | 50 | Last name. |
| middleNames | `string` |  | 100 | Middle names. |
| prefix | `string` |  | 20 | Name prefix. |
| suffix | `string` |  | 20 | Name suffix. |

### Wifi

Defines a Wifi connection.

| Attribute | Type | Mandatory | Length | Description |
|-|-|:-:|-:|-|
| SSID | `string` |  | 50 | SSID. |
| password | `string` |  | 50 | Password. |
| authentication | `string` |  | 10 | Type of authentication. Possible values: WEP, WPA, WPA2-EAP, nopass. |
| isHidden | `bool` |  |  | Is hidden. |
| eapMethod | `string` |  | 10 | EAP method, like TTLS or PWD (WPA2-EAP only). |
| anonymousIdentity | `string` |  | 50 | Anonymous identity (WPA2-EAP only). |
| identity | `string` |  | 50 | Identity (WPA2-EAP only). |
| phase2Method | `string` |  | 10 | Phase 2 method like MSCHAPV2 (WPA2-EAP only). |


# Changelog

## Unreleased

- Replaced SixLabors ImageSharp with SkiaSharp (MIT) for image handling, removing the SixLabors license requirement. The library now targets .NET 10.
- **Input images:** TIFF and TGA images can no longer be decoded. Supported input formats are PNG, JPEG, GIF, BMP and WebP (see [Images](#images)).
- **GIF output:** images with more than 256 colors, such as QR Codes with a colored overlay, are now reduced to a fixed palette. Barcodes without an overlay are not affected.
- **Output format fix:** `EncodeCalendarEvent`, `EncodeContact`, `EncodeEmail`, `EncodeLocation`, `EncodeSMS` and `EncodeWifi` ignored `outputFormat` and always returned PNG. They now honor it.
- **DecodeMulti:** with `detectionImage` set, each barcode now gets an image with only its own detection marks. Before, the marks of the previous barcodes accumulated on the same image.
- Images that are not in a supported format now fail with an `InvalidDataException`.

# Thanks

Many thanks to the team of the [zxing project](https://github.com/zxing/zxing) for their great work and to Michael Jahn for creating the .NET port! Image handling is done with [SkiaSharp](https://github.com/mono/SkiaSharp).