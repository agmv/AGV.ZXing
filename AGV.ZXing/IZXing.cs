using AGV.ZXing.Structures;
using OutSystems.ExternalLibraries.SDK;

namespace AGV.ZXing
{

    [OSInterface(Description = @"Provides actions to encode and decode barcodes. 
The following barcodes are supported by the decoder: UPC-A, UPC-E, EAN-8, EAN-13, Code 39, Code 93, Code 128, ITF, Codabar, MSI, RSS-14 and RSS Expanded, QR Code, Data Matrix, Aztec, PDF-417, MaxiCode (single barcode only), and IMB. The encoder supports the following formats: UPC-A, EAN-8, EAN-13, Code 39, Code 128, ITF, Codabar, Plessey, MSI, QR Code, PDF-417, Aztec, Data Matrix.
Images to decode (and QR Code overlay images) can be PNG, JPEG, GIF, BMP or WebP; other formats, such as TIFF, are not supported. Generated images can be PNG, GIF, WebP, JPG or BMP. Note that external libraries have a 5.5 MB total input size limit.
Source code can be found in git - https://github.com/agmv/AGV.ZXing",
    IconResourceName = "AGV.ZXing.resources.zxing.png", Name = "ZXingLib")]
    public interface IZXingLib
    {
        [OSAction(Description = @"Scans a barcode from an image. Supported image formats: PNG, JPEG, GIF, BMP and WebP.", IconResourceName = "AGV.ZXing.resources.qr_code_scanner.png", ReturnName = "Barcode", ReturnDescription = "The decoded barcode")]
        public Barcode? Decode(
            [OSParameter(DataType = OSDataType.BinaryData, Description = "Image containing the barcode. Supported formats: PNG, JPEG, GIF, BMP and WebP.")]
            byte[] image,
            [OSParameter(DataType = OSDataType.Text, Description = "A hint for the barcode format present in the image")]
            string? formatHint = null,
            [OSParameter(DataType = OSDataType.Boolean, Description = "If true, the returned barcode also includes the original image, as a PNG, with detection marks drawn on the detected barcode.")]
            bool detectionImage = false,
            [OSParameter(DataType = OSDataType.Text, Description = "Specifies what character encoding to use where applicable, e.g. UTF-8, ISO-8859-1")]
            string? encoding = null);

        [OSAction(Description = @"Scans all the barcodes found in an image. MaxiCode is not supported by this action. Supported image formats: PNG, JPEG, GIF, BMP and WebP.", IconResourceName = "AGV.ZXing.resources.qr_code_scanner.png", ReturnName = "Barcodes", ReturnDescription = "A list of the decoded barcodes")]
        public IEnumerable<Barcode>? DecodeMulti(
            [OSParameter(DataType = OSDataType.BinaryData, Description = "Image containing the barcode. Supported formats: PNG, JPEG, GIF, BMP and WebP.")]
            byte[] image,
            [OSParameter(DataType = OSDataType.Text, Description = "A hint for the barcode format present in the image")]
            string? formatHint = null,
            [OSParameter(DataType = OSDataType.Boolean, Description = "If true, each returned barcode also includes the original image, as a PNG, with detection marks drawn only on that barcode.")]
            bool detectionImage = false,
            [OSParameter(DataType = OSDataType.Text, Description = "Specifies what character encoding to use where applicable, e.g. UTF-8, ISO-8859-1")]
            string? encoding = null);

        [OSAction(Description = "Supported barcode encoding formats", IconResourceName = "AGV.ZXing.resources.encoders.png", ReturnName = "Formats", ReturnDescription = "The list of supported barcode encoding formats")]
        public string[] Encoders();


        [OSAction(Description = "Generates a barcode with the received input data. Fails if EAN_13 or UPC_A is requested with a margin smaller than 6, if the output format is not supported, or if the overlay image covers too much of the QR Code for the chosen error correction level.", IconResourceName = "AGV.ZXing.resources.qr_code.png",
                    ReturnName = "BarcodeImage", ReturnType = OSDataType.BinaryData, ReturnDescription = "The encoded barcode binary")]
        public byte[] Encode(
            [OSParameter(DataType = OSDataType.Text, Description = "Contents to encode as a barcode")]
            string contents,
            [OSParameter(DataType = OSDataType.Text, Description = "Barcode format, e.g. QR_CODE or CODE_128. Use the Encoders action to get the supported values.")]
            string format,
            [OSParameter(DataType = OSDataType.Integer, Description = "Width of the barcode image")]
            int width,
            [OSParameter(DataType = OSDataType.Integer, Description = "Height of the barcode image")]
            int height,
            [OSParameter(DataType = OSDataType.Integer, Description = "Specifies margin, in pixels, to use when generating the barcode. The meaning can vary by format; for example it controls margin before and after the barcode horizontally for most 1D formats. EAN_13 and UPC_A require a margin of at least 6.")]
            int margin,
            [OSParameter(DataType = OSDataType.Boolean, Description = "If true, the content string is not written in the output image. Only applies to 1D barcodes; 2D barcodes, such as QR Code, never include the content text.")]
            bool pureBarcode,
            [OSParameter(DataType = OSDataType.Boolean, Description = "Specifies whether the data should be encoded to the GS1 standard; FNC1 character is added in front of the data")]
            bool gS1Format,
            [OSParameter(DataType = OSDataType.Boolean, Description = "Don't add a white area around the generated barcode if the requested size is larger than then barcode.")]
            bool noPadding,
            [OSParameter(DataType = OSDataType.Text, Description = "Specifies what character encoding to use where applicable, e.g. UTF-8, ISO-8859-1")]
            string? encoding = null,
            [OSParameter(DataType = OSDataType.Text, Description = @"Specifies what degree of error correction to use, for example in QR Codes. Type depends on the encoder. 
            For example for QR codes it can be L (~7% correction), M (~15% correction), Q (~25% correction), and H (~30% correction).
            For Aztec it is integer representing the minimal percentage of error correction words. Note: an Aztec symbol should have a minimum of 25% EC words. 
            For PDF417 it is integer between 0 and 8")]
            string? ecl = null,
            [OSParameter(DataType = OSDataType.Integer, Description = "Specifies the exact version of QR code to be encoded. An integer, range 1 to 40.")]
            int? qRCodeVersion = 0,
            [OSParameter(DataType = OSDataType.BinaryData, Description = "QR Code only (ignored for other formats). Image drawn at the center of the QR Code with 80% opacity. Supported formats: PNG, JPEG, GIF, BMP and WebP. When the error correction level is set, the overlay is rejected if it covers more than 7% (L), 15% (M), 25% (Q) or 30% (H) of the QR Code. Without it no check is made, so make sure the QR Code is still readable.")]
            byte[]? overlayImage = null,
            [OSParameter(Description = "For datamatrix barcodes only. Possible values are none, square, and rectangle. Forces the barcode shape to be a square, a rectangle, or doesn't force it.")]
            string? forceShape = "none",
            [OSParameter(Description = "Output image format. Default: PNG. Supported formats: PNG, GIF, WEBP, JPG, BMP (not case sensitive; use JPG, not JPEG). GIF images have at most 256 colors, so images with more colors (e.g. with a colored overlay) are reduced to a fixed palette.")]
            string outputFormat = "PNG");

        [OSAction(Description = "Generates a barcode with the received calendar event data", IconResourceName = "AGV.ZXing.resources.event.png",
                ReturnName = "BarcodeImage", ReturnType = OSDataType.BinaryData, ReturnDescription = "The encoded barcode binary")]
        public byte[] EncodeCalendarEvent(
            [OSParameter(Description = "Calendar event to encode as a barcode")]
            CalendarEvent calendarEvent,
            [OSParameter(DataType = OSDataType.Integer, Description = "Width and height, in pixels, of the (square) barcode image")]
            int size,
            [OSParameter(DataType = OSDataType.BinaryData, Description = "Image drawn at the center of the QR Code with 80% opacity. Supported formats: PNG, JPEG, GIF, BMP and WebP. The size of the overlay is not checked, so make sure the QR Code is still readable.")]
            byte[]? overlayImage = null,
            [OSParameter(Description = "Output image format. Default: PNG. Supported formats: PNG, GIF, WEBP, JPG, BMP (not case sensitive; use JPG, not JPEG). GIF images have at most 256 colors, so images with more colors (e.g. with a colored overlay) are reduced to a fixed palette.")]
            string outputFormat = "PNG");

        [OSAction(Description = "Generates a barcode with the received contact data", IconResourceName = "AGV.ZXing.resources.contact.png",
                ReturnName = "BarcodeImage", ReturnType = OSDataType.BinaryData, ReturnDescription = "The encoded barcode binary")]
        public byte[] EncodeContact(
            [OSParameter(Description = "Contact to encode as a barcode")]
            Contact contact,
            [OSParameter(DataType = OSDataType.Boolean, Description = "Indicates if it uses MECARD format instead of VCARD format")]
            bool isMeCard,
            [OSParameter(DataType = OSDataType.Integer, Description = "Width and height, in pixels, of the (square) barcode image")]
            int size,
            [OSParameter(DataType = OSDataType.BinaryData, Description = "Image drawn at the center of the QR Code with 80% opacity. Supported formats: PNG, JPEG, GIF, BMP and WebP. The size of the overlay is not checked, so make sure the QR Code is still readable.")]
            byte[]? overlayImage = null,
            [OSParameter(Description = "Output image format. Default: PNG. Supported formats: PNG, GIF, WEBP, JPG, BMP (not case sensitive; use JPG, not JPEG). GIF images have at most 256 colors, so images with more colors (e.g. with a colored overlay) are reduced to a fixed palette.")]
            string outputFormat = "PNG");

        [OSAction(Description = "Generates a barcode with the received email address", IconResourceName = "AGV.ZXing.resources.email.png",
                ReturnName = "BarcodeImage", ReturnType = OSDataType.BinaryData, ReturnDescription = "The encoded barcode binary")]
        public byte[] EncodeEmail(
            [OSParameter(DataType = OSDataType.Text, Description = "Email to encode")]
            string email,
            [OSParameter(DataType = OSDataType.Integer, Description = "Width and height, in pixels, of the (square) barcode image")]
            int size,
            [OSParameter(DataType = OSDataType.BinaryData, Description = "Image drawn at the center of the QR Code with 80% opacity. Supported formats: PNG, JPEG, GIF, BMP and WebP. The size of the overlay is not checked, so make sure the QR Code is still readable.")]
            byte[]? overlayImage = null,
            [OSParameter(Description = "Output image format. Default: PNG. Supported formats: PNG, GIF, WEBP, JPG, BMP (not case sensitive; use JPG, not JPEG). GIF images have at most 256 colors, so images with more colors (e.g. with a colored overlay) are reduced to a fixed palette.")]
            string outputFormat = "PNG");

        [OSAction(Description = "Generates a barcode with the received geo location", IconResourceName = "AGV.ZXing.resources.gps.png",
                ReturnName = "BarcodeImage", ReturnType = OSDataType.BinaryData, ReturnDescription = "The encoded barcode binary")]
        public byte[] EncodeLocation(
            [OSParameter(DataType = OSDataType.Text, Description = "Latitude")]
            string latitude,
            [OSParameter(DataType = OSDataType.Text, Description = "Longitude")]
            string longitude,
            [OSParameter(DataType = OSDataType.Integer, Description = "Width and height, in pixels, of the (square) barcode image")]
            int size,
            [OSParameter(DataType = OSDataType.BinaryData, Description = "Image drawn at the center of the QR Code with 80% opacity. Supported formats: PNG, JPEG, GIF, BMP and WebP. The size of the overlay is not checked, so make sure the QR Code is still readable.")]
            byte[]? overlayImage = null,
            [OSParameter(Description = "Output image format. Default: PNG. Supported formats: PNG, GIF, WEBP, JPG, BMP (not case sensitive; use JPG, not JPEG). GIF images have at most 256 colors, so images with more colors (e.g. with a colored overlay) are reduced to a fixed palette.")]
            string outputFormat = "PNG");

        [OSAction(Description = "Generates a barcode with the received phone number", IconResourceName = "AGV.ZXing.resources.phone.png",
                ReturnName = "BarcodeImage", ReturnType = OSDataType.BinaryData, ReturnDescription = "The encoded barcode binary")]
        public byte[] EncodePhoneNumber(
            [OSParameter(DataType = OSDataType.PhoneNumber, Description = "Phone number to encode")]
            string phoneNumber,
            [OSParameter(DataType = OSDataType.Boolean, Description = "Indicates if it generates a facetime call")]
            bool isFacetime,
            [OSParameter(DataType = OSDataType.Integer, Description = "Width and height, in pixels, of the (square) barcode image")]
            int size,
            [OSParameter(DataType = OSDataType.BinaryData, Description = "Image drawn at the center of the QR Code with 80% opacity. Supported formats: PNG, JPEG, GIF, BMP and WebP. The size of the overlay is not checked, so make sure the QR Code is still readable.")]
            byte[]? overlayImage = null,
            [OSParameter(Description = "Output image format. Default: PNG. Supported formats: PNG, GIF, WEBP, JPG, BMP (not case sensitive; use JPG, not JPEG). GIF images have at most 256 colors, so images with more colors (e.g. with a colored overlay) are reduced to a fixed palette.")]
            string outputFormat = "PNG");

        [OSAction(Description = "Generates a barcode with the received SMS content", IconResourceName = "AGV.ZXing.resources.sms.png",
                ReturnName = "BarcodeImage", ReturnType = OSDataType.BinaryData, ReturnDescription = "The encoded barcode binary")]
        public byte[] EncodeSMS(
            [OSParameter(DataType = OSDataType.PhoneNumber, Description = "Phone number")]
            string phoneNumber,
            [OSParameter(DataType = OSDataType.Text, Description = "Message")]
            string message,
            [OSParameter(DataType = OSDataType.Integer, Description = "Width and height, in pixels, of the (square) barcode image")]
            int size,
            [OSParameter(DataType = OSDataType.BinaryData, Description = "Image drawn at the center of the QR Code with 80% opacity. Supported formats: PNG, JPEG, GIF, BMP and WebP. The size of the overlay is not checked, so make sure the QR Code is still readable.")]
            byte[]? overlayImage = null,
            [OSParameter(Description = "Output image format. Default: PNG. Supported formats: PNG, GIF, WEBP, JPG, BMP (not case sensitive; use JPG, not JPEG). GIF images have at most 256 colors, so images with more colors (e.g. with a colored overlay) are reduced to a fixed palette.")]
            string outputFormat = "PNG");

        [OSAction(Description = "Generates a barcode with the Wifi connection information", IconResourceName = "AGV.ZXing.resources.wifi.png",
                ReturnName = "BarcodeImage", ReturnType = OSDataType.BinaryData, ReturnDescription = "The encoded barcode binary")]
        public byte[] EncodeWifi(
            [OSParameter(Description = "Wifi data")]
            Wifi wifi,
            [OSParameter(DataType = OSDataType.Integer, Description = "Width and height, in pixels, of the (square) barcode image")]
            int size,
            [OSParameter(DataType = OSDataType.BinaryData, Description = "Image drawn at the center of the QR Code with 80% opacity. Supported formats: PNG, JPEG, GIF, BMP and WebP. The size of the overlay is not checked, so make sure the QR Code is still readable.")]
            byte[]? overlayImage = null,
            [OSParameter(Description = "Output image format. Default: PNG. Supported formats: PNG, GIF, WEBP, JPG, BMP (not case sensitive; use JPG, not JPEG). GIF images have at most 256 colors, so images with more colors (e.g. with a colored overlay) are reduced to a fixed palette.")]
            string outputFormat = "PNG");

    }
}
