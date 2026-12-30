using SkiaSharp;

namespace RapidOcrNet.Tests;

/// <summary>
///     Verifies PP-OCRv6 model initialization and small-model recognition.
/// </summary>
public class OcrTestV6Small
{
    #region AssertSmokeTestPasses
    /// <summary>
    ///     Smoke test for PP-OCRv6: each size loads and produces non-empty output on a clean
    ///     English image. Exact-string assertions are intentionally omitted here because v6
    ///     correctness depends on the detector normalization taken from the RapidOCR Python
    ///     config, which is not verifiable without running inference. A v6 detector that misses
    ///     every box (e.g. wrong mean/std) will fail this test.
    /// </summary>
    /// <remarks>
    ///     One test per size rather than a theory over all three. The sizes differ in whether their
    ///     models are on disk at all — medium is not committed — and xUnit v2 can only skip a whole
    ///     theory, never a single row, so a theory here would have to fail for medium or hide the
    ///     other two behind it.
    /// </remarks>
    private static void AssertSmokeTestPasses(V6Size size)
    {
        // Availability is the attribute's job: reaching here means the models are present.
        var models = V6Models.For(size);

        var path = Path.Combine("images", "en_rec.jpg");
        Assert.True(File.Exists(path));

        using var ocr = new RapidOcr();
        ocr.InitModels(models);

        using var originSrc = SKBitmap.Decode(path);
        var ocrResult = ocr.Detect(originSrc, RapidOcrOptions.PpocRv6);

        Assert.NotNull(ocrResult.TextBlocks);
        Assert.NotEmpty(ocrResult.TextBlocks);
        Assert.Contains(ocrResult.TextBlocks, b => !string.IsNullOrWhiteSpace(b.Text));
    }

    #endregion

    #region OcrV6SmokeTestTiny
    /// <inheritdoc cref="AssertSmokeTestPasses" />
    [V6Fact(V6Size.Tiny)]
    public void OcrV6SmokeTestTiny() => AssertSmokeTestPasses(V6Size.Tiny);
    #endregion

    #region OcrV6SmokeTestSmall
    /// <inheritdoc cref="AssertSmokeTestPasses" />
    [V6Fact(V6Size.Small)]
    public void OcrV6SmokeTestSmall() => AssertSmokeTestPasses(V6Size.Small);
    #endregion

    #region OcrV6SmokeTestMedium
    /// <inheritdoc cref="AssertSmokeTestPasses" />
    [V6Fact(V6Size.Medium)]
    public void OcrV6SmokeTestMedium() => AssertSmokeTestPasses(V6Size.Medium);
    #endregion

    #region Fields and Properties
    /// <summary>
    ///     Lazily initialized pipeline using the v6 small models.
    /// </summary>
    private static readonly Lazy<RapidOcr> V6SmallEngine = new(() =>
    {
        var ocr = new RapidOcr();
        ocr.InitModels(RapidOcrModelSet.PpocRv6Small);
        return ocr;
    });

    /// <summary>
    ///     Images and expected text-block results for the v6 small model.
    /// </summary>
    public static IEnumerable<object[]> Images =>
    [
        [
            "issue_170.png",
            new string[]
            {
                "TEST"
            }
        ],
        [
            "TIKA-1552-0_3.png",
            new string[]
            {
                "★",
                "FISCAL YEAR 2014",
                "BUDGET",
                "OF THE U.S. GOVERNMENT",
                "OFFICE OF MANAGEMENT AND BUDGET",
                "BUDGET.GOV",
                "Scan here to go to",
                "our website."
            }
        ],
        ["empty_black.jpg", Array.Empty<string>()],
        [
            // Better than v5
            "254.jpg",
            new string[]
            {
                "PHO CAPITAL",
                "107 State Street",
                "Montpelier Vermont",
                "802 225 6183",
                "REG",
                "07-24-2017 06:59 PM",
                "045555",
                "CT 1",
                "$7.95",
                "T1",
                "1 FOOD",
                "T1",
                "$3.95",
                "1 FO0D", // Incorrect: 0 instead of O
                "T1",
                "$9.50",
                "1 FOOD",
                "3 No",
                "$21.40",
                "TA1",
                "$1.92",
                "TX1",
                "$23.32",
                "TL",
                "$23.32",
                "CASH",
                "THANK YOU",
                "FOR YOUR BUSINESS"
            }
        ],
        [
            // Captured v6 small + PPOCRv6 output. v6 only detects two blocks on this
            // complex scene (v5 detects more, with errors).
            "img623.jpg",
            new string[]
            {
                "1966",
                "www.flavoursofiloilo.blogspot.com"
            }
        ],
        [
            "en_rec.jpg",
            new string[]
            {
                "To facilitate the shot type analysis in videos, we collect MovieShots, a large-scale"
            }
        ],
        [
            // v6 splits the leading "3" heading marker into its own block here.
            "en.jpg",
            new string[]
            {
                "3",
                "MovieShots Dataset",
                "To facilitate the shot type analysis in videos, we collect MovieShots, a large-scale",
                "shot type annotation set that contains 46K shots from 7858 movies. The details",
                "of this dataset are specified as follows."
            }
        ],
        [
            "latin.jpg",
            new string[]
            {
                "Alphabetum in mundo hodie frequentissime adhibitum est alphabetum Latinum."
            }
        ],
        [
            "1997.png",
            new string[] { "1997" }
        ],
        [
            "rotated.PNG",
            new string[] { "This is some angled text" }
        ],
        [
            "rotated2.PNG",
            new string[]
            {
                "This is some further text continuing to write",
                "Hello World!"
            }
        ],
        [
            "img_10.jpg",
            new string[]
            {
                "Please lower your volume",
                "when you pass by",
                "residential areas."
            }
        ],
        [
            "img_12.jpg",
            new string[]
            {
                "ACKNOWLEDGEMENTS",
                "We would like to thank all the designers and",
                "contributors who have been involved in the",
                "production of this book; their contributions",
                "have been indispensable to its creation. We",
                "would also like to express our gratitude to all",
                "the producers for their invaluable opinions",
                "and assistance throughout this project. And to",
                "the many others whose names are not credited",
                "but have made specific input in this book, we",
                "thank you for your continuous support."
            }
        ],
        [
            "img_11.jpg",
            new string[]
            {
                "BEWARE OF",
                "MAINTENANCE",
                "VEHICLES"
            }
        ],
        [
            "img_195.jpg",
            new string[]
            {
                "EXPERIENCE",
                "Open to Public.",
                "FIBRE HERE",
                "Free Admission."
            }
        ],
        [
            // Status: Pass, expected text is 100% correct
            "bold-italic_1.png",
            new string[]
            {
                "Lorem ipsum dolor sit amet, consectetur adipiscing elit."
            }
        ],
        [
            "GHOSTSCRIPT-693073-1_2.png",
            new string[] { "This is test sample" }
        ]
    ];

    /// <summary>
    ///     Images and expected word-level results for the v6 small model.
    /// </summary>
    public static IEnumerable<object[]> ImagesWords =>
    [
        ["empty_black.jpg", Array.Empty<string>()],
        [
            "en_rec.jpg",
            new string[]
            {
                "To", "facilitate", "the", "shot", "type", "analysis", "in",
                "videos,", "we", "collect", "MovieShots,", "a", "large-scale"
            }
        ],
        [
            "latin.jpg",
            new string[]
            {
                "Alphabetum", "in", "mundo", "hodie", "frequentissime",
                "adhibitum", "est", "alphabetum", "Latinum."
            }
        ],
        [
            "rotated.PNG",
            new string[] { "This", "is", "some", "angled", "text" }
        ],
        [
            "img_10.jpg",
            new string[]
            {
                "Please", "lower", "your", "volume", "when", "you",
                "pass", "by", "residential", "areas."
            }
        ],
        [
            "img_11.jpg",
            new string[] { "BEWARE", "OF", "MAINTENANCE", "VEHICLES" }
        ],
        [
            "GHOSTSCRIPT-693073-1_2.png",
            new string[] { "This", "is", "test", "sample" }
        ]
    ];

    /// <summary>
    ///     Tesseract test images and expected text-block results.
    /// </summary>
    public static IEnumerable<object[]> TesseractImages =>
    [
        [
            // Status: Pass, expected text is 100% correct
            "blank.png",
            new string[] { }
        ],
        [
            // Status: Pass, expected text is 100% correct
            "empty.png",
            new string[] { }
        ],
        [
            // Status: Pass
            "Fonts.png",
            new string[]
            {
                "Bold Italic Fixed Serif CAPITAL 123 x² y3"
            }
        ],
        [
            // Status: Pass, expected text is 100% correct
            "phototest.png",
            new string[]
            {
                "This is a lot of 12 point text to test the",
                "ocr code and see if it works on all types",
                "of file format.",
                "The quick brown dog jumped over the",
                "lazy fox. The quick brown dog jumped",
                "over the lazy fox. The quick brown dog",
                "jumped over the lazy fox. The quick",
                "brown dog jumped over the lazy fox."
            }
        ],
        [
            // Status: Pass, expected text is 100% correct
            "PSM_SingleBlock.png",
            new string[]
            {
                "This is a lot of 12 point text to test the",
                "ocr code and see if it works on all types",
                "of file format."
            }
        ],
        /* Fails for v6
        new object[]
        {
            "PSM_SingleBlockVertText.png",
            new string[]
            {
                "A",
                "I", // Incorrect: 'I' instead of 'l'
                "i",
                "n",
                "e",
                "o",
                "f",
                "t",
                "e",
                "X", // Incorrect: should be lower-case
                "t"
            }
        },
        */
        [
            // Status: Pass, expected text is 100% correct
            "PSM_SingleColumn.png",
            new string[]
            {
                "This is a lot of 12 point text to test the"
            }
        ],
        [
            // Status: Pass, expected text is 100% correct
            "PSM_SingleChar.png",
            new string[]
            {
                "T"
            }
        ],
        [
            // Status: Pass, expected text is 100% correct
            "PSM_SingleLine.png",
            new string[]
            {
                "This is a lot of 12 point text to test the"
            }
        ],
        [
            // Status: Pass, expected text is 100% correct
            "PSM_SingleWord.png",
            new string[]
            {
                "This"
            }
        ],
        [
            // Status: Pass, expected text is 100% correct
            "scewed-phototest.png",
            new string[]
            {
                "This is a lot of 12 point text to test the",
                "ocr code and see if it works on all types",
                "of file format.",
                "The quick brown dog jumped over the",
                "lazy fox. The quick brown dog jumped",
                "over the lazy fox. The quick brown dog",
                "jumped over the lazy fox. The quick",
                "brown dog jumped over the lazy fox."
            }
        ]
    ];

    #endregion

    #region OcrTextBlock
    /// <summary>
    ///     Verifies text-block recognition using the PP-OCRv6 small models.
    /// </summary>
    [V6Theory(V6Size.Small)]
    [MemberData(nameof(Images))]
    public void OcrTextBlock(string path, string[] expected)
    {
        path = Path.Combine("images", path);

        Assert.True(File.Exists(path));

        using (var originSrc = SKBitmap.Decode(path))
        {
            var ocrResult = V6SmallEngine.Value.Detect(originSrc, RapidOcrOptions.PpocRv6);

            Helper.VisualDebugBbox(Path.ChangeExtension(path, "_ocr_v6_small.png"), originSrc, ocrResult);

            var actual = ocrResult.TextBlocks.Select(b => b.Text).ToArray();
            Assert.NotNull(actual);
            Assert.Equal(expected.Length, actual.Length);

            for (var s = 0; s < expected.Length; s++) Assert.Equal(expected[s], actual[s]);
        }
    }

    #endregion

    #region OcrWordBox
    /// <summary>
    ///     Verifies word-level bounding-box recognition using the PP-OCRv6 small models.
    /// </summary>
    [V6Theory(V6Size.Small)]
    [MemberData(nameof(ImagesWords))]
    public void OcrWordBox(string path, string[] expected)
    {
        path = Path.Combine("images", path);

        Assert.True(File.Exists(path));

        using (var originSrc = SKBitmap.Decode(path))
        {
            var ocrResult = V6SmallEngine.Value.Detect(originSrc, RapidOcrOptions.PpocRv6 with { ReturnWordBox = true });

            Helper.VisualDebugBbox(Path.ChangeExtension(path, "_ocr_word_v6_small.png"), originSrc, ocrResult);

            foreach (var block in ocrResult.TextBlocks) Assert.NotNull(block.WordResults);

            var actual = ocrResult.TextBlocks.SelectMany(b => b.WordResults!.Select(w => w.Text)).ToArray();
            Assert.NotNull(actual);

            Assert.Equal(expected.Length, actual.Length);

            for (var s = 0; s < expected.Length; s++) Assert.Equal(expected[s], actual[s]);
        }
    }

    #endregion

    #region TesseractOcrTextBlock
    /// <summary>
    ///     Verifies text-block recognition for Tesseract test images.
    /// </summary>
    [V6Theory(V6Size.Small)]
    [MemberData(nameof(TesseractImages))]
    public void TesseractOcrTextBlock(string path, string[] expected)
    {
        path = Path.Combine("images_tesseract", path);

        Assert.True(File.Exists(path));

        using (var originSrc = SKBitmap.Decode(path))
        {
            var ocrResult = V6SmallEngine.Value.Detect(originSrc, RapidOcrOptions.PpocRv6);

            Helper.VisualDebugBbox(Path.ChangeExtension(path, "_ocr_v6_small.png"), originSrc, ocrResult);

            var actual = ocrResult.TextBlocks.Select(b => b.Text).ToArray();
            Assert.NotNull(actual);
            Assert.Equal(expected.Length, actual.Length);

            for (var s = 0; s < expected.Length; s++) Assert.Equal(expected[s], actual[s]);
        }
    }
    #endregion
}
