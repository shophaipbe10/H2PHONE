using H2PHONE.Core.Models.WorkFlow;
using H2PHONE.Core.Services.Android;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using System.Xml.XPath;

namespace H2PHONE.Core.Services.WorkFlow.Helpers
{
    public static class WorkflowElementHelper
    {
        private const double DefaultTimeoutSeconds = 5;
        private const int FindRetryDelayMilliseconds = 500;
        private const int DumpReadRetryCount = 4;
        private const int DumpReadRetryDelayMilliseconds = 250;

        public static async Task<ElementBounds?> FindElementAsync(
            string deviceId,
            string by,
            string value,
            double timeoutSeconds,
            bool autoScroll = false,
            int maxScrollAttempts = 5,
            CancellationToken cancellationToken = default
        )
        {
            if (string.IsNullOrWhiteSpace(deviceId))
            {
                throw new ArgumentException(
                    "Device ID không được để trống",
                    nameof(deviceId)
                );
            }

            string normalizedBy = NormalizeBy(by);
            string normalizedValue = NormalizeSelector(value);

            if (string.IsNullOrWhiteSpace(normalizedBy))
            {
                throw new Exception(
                    $"Selector không được hỗ trợ: {by}"
                );
            }

            if (string.IsNullOrWhiteSpace(normalizedValue))
            {
                throw new Exception(
                    "Giá trị selector không được để trống"
                );
            }

            double safeTimeoutSeconds =
                timeoutSeconds > 0
                    ? timeoutSeconds
                    : DefaultTimeoutSeconds;

            int safeMaxScrollAttempts = autoScroll
                ? Math.Max(0, maxScrollAttempts)
                : 0;

            for (int scrollAttempt = 0; scrollAttempt <= safeMaxScrollAttempts; scrollAttempt++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                DateTime viewportStartedAt = DateTime.UtcNow;
                string lastXml = string.Empty;
                string? lastDumpError = null;
                bool receivedHierarchy = false;

                // Retry tìm trong viewport hiện tại cho tới hết timeout. Chỉ sau
                // đó mới cuộn, tránh mỗi lần dump UI lại trở thành một lần cuộn.
                while ((DateTime.UtcNow - viewportStartedAt).TotalSeconds < safeTimeoutSeconds)
                {
                    try
                    {
                        lastXml = await DumpUiXmlAsync(deviceId, cancellationToken);
                        receivedHierarchy = true;
                    }
                    catch (Exception ex) when (ex is InvalidOperationException or TimeoutException)
                    {
                        lastDumpError = ex.Message;
                        await Task.Delay(FindRetryDelayMilliseconds, cancellationToken);
                        continue;
                    }

                    ElementBounds? bounds = FindElementBounds(
                        lastXml,
                        normalizedBy,
                        normalizedValue
                    );

                    if (bounds != null)
                    {
                        return bounds;
                    }

                    await Task.Delay(FindRetryDelayMilliseconds, cancellationToken);
                }

                if (!receivedHierarchy)
                {
                    throw new InvalidOperationException(
                        $"Không lấy được UI hierarchy trên thiết bị {deviceId}: {lastDumpError}"
                    );
                }

                if (scrollAttempt < safeMaxScrollAttempts)
                {
                    ElementBounds? scrollBounds = FindScrollBounds(lastXml);
                    if (scrollBounds != null)
                    {
                        int centerX = scrollBounds.CenterX;
                        int height = scrollBounds.Y2 - scrollBounds.Y1;
                        int startY = scrollBounds.Y1 + (int)(height * 0.8);
                        int endY = scrollBounds.Y1 + (int)(height * 0.25);

                        if (startY > endY)
                        {
                            ADBService.Swipe(deviceId, centerX, startY, centerX, endY, 400);
                        }
                    }

                    await Task.Delay(FindRetryDelayMilliseconds, cancellationToken);
                }
            }

            return null;
        }

        private static ElementBounds? FindScrollBounds(string xml)
        {
            XDocument? document = DumpDocument(xml);
            if (document == null)
            {
                return null;
            }

            IEnumerable<XElement> nodes = document.Descendants("node");
            ElementBounds? scrollableBounds = nodes
                .Where(item => string.Equals(item.Attribute("scrollable")?.Value, "true", StringComparison.OrdinalIgnoreCase))
                .Select(item => ParseElementBounds(item.Attribute("bounds")?.Value ?? string.Empty))
                .Where(bounds => bounds != null)
                .OrderByDescending(bounds => (bounds!.X2 - bounds.X1) * (bounds.Y2 - bounds.Y1))
                .FirstOrDefault();

            if (scrollableBounds != null)
            {
                return scrollableBounds;
            }

            return nodes
                .Select(item => ParseElementBounds(item.Attribute("bounds")?.Value ?? string.Empty))
                .Where(bounds => bounds != null)
                .OrderByDescending(bounds => (bounds!.X2 - bounds.X1) * (bounds.Y2 - bounds.Y1))
                .FirstOrDefault();
        }

        public static async Task<string?> FindElementTextAsync(
            string deviceId,
            string by,
            string value,
            double timeoutSeconds,
            CancellationToken cancellationToken = default
        )
        {
            string normalizedBy = NormalizeBy(by);
            string normalizedValue = NormalizeSelector(value);
            if (string.IsNullOrWhiteSpace(normalizedBy) || string.IsNullOrWhiteSpace(normalizedValue))
            {
                throw new Exception($"Selector không hợp lệ: {by}={value}");
            }

            double safeTimeoutSeconds = timeoutSeconds > 0 ? timeoutSeconds : DefaultTimeoutSeconds;
            DateTime startedAt = DateTime.UtcNow;
            string? lastDumpError = null;
            bool receivedHierarchy = false;
            while ((DateTime.UtcNow - startedAt).TotalSeconds < safeTimeoutSeconds)
            {
                cancellationToken.ThrowIfCancellationRequested();
                string xml;
                try
                {
                    xml = await DumpUiXmlAsync(deviceId, cancellationToken);
                    receivedHierarchy = true;
                }
                catch (Exception ex) when (ex is InvalidOperationException or TimeoutException)
                {
                    lastDumpError = ex.Message;
                    await Task.Delay(FindRetryDelayMilliseconds, cancellationToken);
                    continue;
                }

                XElement? element = FindElement(DumpDocument(xml), normalizedBy, normalizedValue);
                if (element != null)
                {
                    string elementText = element.Attribute("text")?.Value ?? string.Empty;
                    return string.IsNullOrWhiteSpace(elementText)
                        ? element.Attribute("content-desc")?.Value ?? string.Empty
                        : elementText;
                }

                await Task.Delay(FindRetryDelayMilliseconds, cancellationToken);
            }

            if (!receivedHierarchy)
            {
                throw new InvalidOperationException(
                    $"Không lấy được UI hierarchy trên thiết bị {deviceId}: {lastDumpError}"
                );
            }

            return null;
        }

        private static XDocument? DumpDocument(string xml)
        {
            if (string.IsNullOrWhiteSpace(xml)) return null;
            try { return XDocument.Parse(xml); }
            catch { return null; }
        }

        private static XElement? FindElement(XDocument? document, string by, string value)
        {
            if (document == null) return null;
            if (by.Equals("xpath", StringComparison.OrdinalIgnoreCase))
            {
                try
                {
                    XElement? xpathElement = document.XPathSelectElement(value);
                    if (xpathElement != null) return xpathElement;
                }
                catch { }

                string resourceId = ExtractXPathAttribute(value, "resource-id");
                string textSelector = ExtractXPathAttribute(value, "text");
                string contentDesc = ExtractXPathAttribute(value, "content-desc");
                string className = ExtractXPathClass(value);

                if (string.IsNullOrWhiteSpace(resourceId) && string.IsNullOrWhiteSpace(textSelector) &&
                    string.IsNullOrWhiteSpace(contentDesc) && string.IsNullOrWhiteSpace(className))
                {
                    return null;
                }

                return document.Descendants("node").FirstOrDefault(item =>
                    IsElementEnabled(item) &&
                    (string.IsNullOrWhiteSpace(resourceId) || NormalizeSelector(item.Attribute("resource-id")?.Value).Equals(resourceId, StringComparison.OrdinalIgnoreCase)) &&
                    (string.IsNullOrWhiteSpace(textSelector) || NormalizeSelector(item.Attribute("text")?.Value).Equals(textSelector, StringComparison.OrdinalIgnoreCase)) &&
                    (string.IsNullOrWhiteSpace(contentDesc) || NormalizeSelector(item.Attribute("content-desc")?.Value).Equals(contentDesc, StringComparison.OrdinalIgnoreCase)) &&
                    (string.IsNullOrWhiteSpace(className) || NormalizeSelector(item.Attribute("class")?.Value).Equals(className, StringComparison.OrdinalIgnoreCase))
                );
            }

            return document.Descendants("node")
                .FirstOrDefault(item => IsElementEnabled(item) && IsElementMatched(item, by, value));
        }

        private static async Task<string> DumpUiXmlAsync(
            string deviceId,
            CancellationToken cancellationToken
        )
        {
            const string dumpFilePath = "/sdcard/window_dump.xml";

            try
            {
                ADBService.ShellNoReturn(deviceId, $"rm -f {dumpFilePath}");

                string? dumpError = null;
                bool dumpSucceeded = false;
                foreach (bool compressed in new[] { false, true })
                {
                    try
                    {
                        string dumpOutput = await ADBCommandService.ExecuteAdbAsync(
                            deviceId,
                            compressed
                                ? ["shell", "uiautomator", "dump", "--compressed", dumpFilePath]
                                : ["shell", "uiautomator", "dump", dumpFilePath],
                            15000,
                            cancellationToken
                        );

                        if (dumpOutput.Contains("dumped to:", StringComparison.OrdinalIgnoreCase))
                        {
                            dumpSucceeded = true;
                            break;
                        }

                        dumpError = dumpOutput;
                    }
                    catch (Exception ex) when (ex is InvalidOperationException or TimeoutException)
                    {
                        dumpError = ex.Message;
                    }
                }

                if (!dumpSucceeded)
                {
                    throw new InvalidOperationException($"uiautomator dump không hoàn tất: {dumpError}");
                }

                for (
                    int retry = 0;
                    retry < DumpReadRetryCount;
                    retry++
                )
                {
                    await Task.Delay(
                        DumpReadRetryDelayMilliseconds,
                        cancellationToken
                    );

                    string output = await ADBCommandService.ExecuteAdbAsync(
                        deviceId,
                        ["shell", "cat", dumpFilePath],
                        5000,
                        cancellationToken
                    );

                    string xml = ExtractHierarchyXml(
                        output
                    );

                    if (!string.IsNullOrWhiteSpace(xml))
                    {
                        return xml;
                    }
                }

                throw new InvalidOperationException("uiautomator dump đã chạy nhưng không đọc được XML hợp lệ.");
            }
            finally
            {
                ADBService.ShellNoReturn(
                    deviceId,
                    $"rm -f {dumpFilePath}"
                );
            }
        }

        private static string ExtractHierarchyXml(
            string? output
        )
        {
            if (string.IsNullOrWhiteSpace(output))
            {
                return string.Empty;
            }

            int startIndex = output.IndexOf(
                "<hierarchy",
                StringComparison.OrdinalIgnoreCase
            );

            int endIndex = output.LastIndexOf(
                "</hierarchy>",
                StringComparison.OrdinalIgnoreCase
            );

            if (
                startIndex < 0 ||
                endIndex < startIndex
            )
            {
                return string.Empty;
            }

            return output
                .Substring(
                    startIndex,
                    endIndex -
                    startIndex +
                    "</hierarchy>".Length
                )
                .Trim();
        }

        private static ElementBounds? FindElementBounds(
            string xml,
            string by,
            string value
        )
        {
            if (string.IsNullOrWhiteSpace(xml))
            {
                return null;
            }

            XDocument document;

            try
            {
                document = XDocument.Parse(xml);
            }
            catch
            {
                return null;
            }

            if (
                by.Equals(
                    "xpath",
                    StringComparison.OrdinalIgnoreCase
                )
            )
            {
                return FindElementBoundsByXPath(
                    document,
                    value
                )
                ?? FindElementBoundsByInspectorXPath(
                    document,
                    value
                );
            }

            foreach (
                XElement item
                in document.Descendants("node")
            )
            {
                if (!IsElementEnabled(item))
                {
                    continue;
                }

                if (!IsElementMatched(item, by, value))
                {
                    continue;
                }

                string boundsValue =
                    item.Attribute("bounds")?.Value
                    ?? string.Empty;

                ElementBounds? bounds =
                    ParseElementBounds(boundsValue);

                if (bounds != null)
                {
                    return bounds;
                }
            }

            return null;
        }

        private static bool IsElementEnabled(
            XElement item
        )
        {
            string enabled =
                item.Attribute("enabled")?.Value
                ?? string.Empty;

            return !enabled.Equals(
                "false",
                StringComparison.OrdinalIgnoreCase
            );
        }

        private static bool IsElementMatched(
            XElement item,
            string by,
            string value
        )
        {
            string elementText = NormalizeSelector(
                item.Attribute("text")?.Value
            );

            string resourceId = NormalizeSelector(
                item.Attribute("resource-id")?.Value
            );

            string contentDesc = NormalizeSelector(
                item.Attribute("content-desc")?.Value
            );

            string className = NormalizeSelector(
                item.Attribute("class")?.Value
            );

            string packageName = NormalizeSelector(
                item.Attribute("package")?.Value
            );

            return by switch
            {
                "text" =>
                    elementText.Equals(
                        value,
                        StringComparison.OrdinalIgnoreCase
                    ),

                "textContains" =>
                    elementText.Contains(
                        value,
                        StringComparison.OrdinalIgnoreCase
                    ),

                "resourceId" =>
                    resourceId.Equals(
                        value,
                        StringComparison.OrdinalIgnoreCase
                    ),

                "resourceIdContains" =>
                    resourceId.Contains(
                        value,
                        StringComparison.OrdinalIgnoreCase
                    ),

                "contentDesc" =>
                    contentDesc.Equals(
                        value,
                        StringComparison.OrdinalIgnoreCase
                    ),

                "contentDescContains" =>
                    contentDesc.Contains(
                        value,
                        StringComparison.OrdinalIgnoreCase
                    ),

                "class" =>
                    className.Equals(
                        value,
                        StringComparison.OrdinalIgnoreCase
                    ),

                "classContains" =>
                    className.Contains(
                        value,
                        StringComparison.OrdinalIgnoreCase
                    ),

                "package" =>
                    packageName.Equals(
                        value,
                        StringComparison.OrdinalIgnoreCase
                    ),

                "packageContains" =>
                    packageName.Contains(
                        value,
                        StringComparison.OrdinalIgnoreCase
                    ),

                _ => false
            };
        }

        private static ElementBounds? FindElementBoundsByXPath(
            XDocument document,
            string xpath
        )
        {
            if (string.IsNullOrWhiteSpace(xpath))
            {
                return null;
            }

            try
            {
                XElement? element =
                    document.XPathSelectElement(xpath);

                string boundsValue =
                    element?.Attribute("bounds")?.Value
                    ?? string.Empty;

                return ParseElementBounds(
                    boundsValue
                );
            }
            catch
            {
                return null;
            }
        }

        private static ElementBounds?
            FindElementBoundsByInspectorXPath(
                XDocument document,
                string xpath
            )
        {
            if (string.IsNullOrWhiteSpace(xpath))
            {
                return null;
            }

            string resourceId =
                ExtractXPathAttribute(
                    xpath,
                    "resource-id"
                );

            string textSelector =
                ExtractXPathAttribute(
                    xpath,
                    "text"
                );

            string contentDesc =
                ExtractXPathAttribute(
                    xpath,
                    "content-desc"
                );

            string className =
                ExtractXPathClass(xpath);

            bool hasSelector =
                !string.IsNullOrWhiteSpace(resourceId) ||
                !string.IsNullOrWhiteSpace(textSelector) ||
                !string.IsNullOrWhiteSpace(contentDesc) ||
                !string.IsNullOrWhiteSpace(className);

            /*
             * Nếu không đọc được bất kỳ selector nào,
             * không được trả về node đầu tiên.
             */
            if (!hasSelector)
            {
                return null;
            }

            foreach (
                XElement item
                in document.Descendants("node")
            )
            {
                if (!IsElementEnabled(item))
                {
                    continue;
                }

                string nodeResourceId =
                    NormalizeSelector(
                        item
                            .Attribute("resource-id")
                            ?.Value
                    );

                string nodeText =
                    NormalizeSelector(
                        item.Attribute("text")?.Value
                    );

                string nodeContentDesc =
                    NormalizeSelector(
                        item
                            .Attribute("content-desc")
                            ?.Value
                    );

                string nodeClass =
                    NormalizeSelector(
                        item.Attribute("class")?.Value
                    );

                if (
                    !string.IsNullOrWhiteSpace(resourceId) &&
                    !nodeResourceId.Equals(
                        resourceId,
                        StringComparison.OrdinalIgnoreCase
                    )
                )
                {
                    continue;
                }

                if (
                    !string.IsNullOrWhiteSpace(textSelector) &&
                    !nodeText.Equals(
                        textSelector,
                        StringComparison.OrdinalIgnoreCase
                    )
                )
                {
                    continue;
                }

                if (
                    !string.IsNullOrWhiteSpace(contentDesc) &&
                    !nodeContentDesc.Equals(
                        contentDesc,
                        StringComparison.OrdinalIgnoreCase
                    )
                )
                {
                    continue;
                }

                if (
                    !string.IsNullOrWhiteSpace(className) &&
                    !nodeClass.Equals(
                        className,
                        StringComparison.OrdinalIgnoreCase
                    )
                )
                {
                    continue;
                }

                string boundsValue =
                    item.Attribute("bounds")?.Value
                    ?? string.Empty;

                ElementBounds? bounds =
                    ParseElementBounds(boundsValue);

                if (bounds != null)
                {
                    return bounds;
                }
            }

            return null;
        }

        private static ElementBounds? ParseElementBounds(
            string bounds
        )
        {
            if (string.IsNullOrWhiteSpace(bounds))
            {
                return null;
            }

            MatchCollection matches =
                Regex.Matches(
                    bounds,
                    @"-?\d+"
                );

            if (matches.Count < 4)
            {
                return null;
            }

            if (
                !int.TryParse(
                    matches[0].Value,
                    out int x1
                ) ||
                !int.TryParse(
                    matches[1].Value,
                    out int y1
                ) ||
                !int.TryParse(
                    matches[2].Value,
                    out int x2
                ) ||
                !int.TryParse(
                    matches[3].Value,
                    out int y2
                )
            )
            {
                return null;
            }

            if (
                x1 < 0 ||
                y1 < 0 ||
                x2 <= x1 ||
                y2 <= y1
            )
            {
                return null;
            }

            return new ElementBounds
            {
                X1 = x1,
                Y1 = y1,
                X2 = x2,
                Y2 = y2
            };
        }

        private static string NormalizeBy(
            string? by
        )
        {
            string normalized =
                by?
                    .Trim()
                    .Replace("_", "")
                    .Replace("-", "")
                    .Replace(" ", "")
                    .ToLowerInvariant()
                ?? string.Empty;

            return normalized switch
            {
                "text" =>
                    "text",

                "textcontains" =>
                    "textContains",

                "resourceid" =>
                    "resourceId",

                "id" =>
                    "resourceId",

                "resourceidcontains" =>
                    "resourceIdContains",

                "idcontains" =>
                    "resourceIdContains",

                "contentdesc" =>
                    "contentDesc",

                "description" =>
                    "contentDesc",

                "accessibilityid" =>
                    "contentDesc",

                "contentdesccontains" =>
                    "contentDescContains",

                "descriptioncontains" =>
                    "contentDescContains",

                "accessibilityidcontains" =>
                    "contentDescContains",

                "class" =>
                    "class",

                "classname" =>
                    "class",

                "classcontains" =>
                    "classContains",

                "classnamecontains" =>
                    "classContains",

                "package" =>
                    "package",

                "packagename" =>
                    "package",

                "packagecontains" =>
                    "packageContains",

                "packagenamecontains" =>
                    "packageContains",

                "xpath" =>
                    "xpath",

                _ =>
                    string.Empty
            };
        }

        private static string NormalizeSelector(
            string? value
        )
        {
            return string.IsNullOrWhiteSpace(value)
                ? string.Empty
                : value
                    .Trim()
                    .Replace("\r", "")
                    .Replace("\n", "")
                    .Replace("\t", "");
        }

        private static string ExtractXPathAttribute(
            string xpath,
            string attributeName
        )
        {
            if (
                string.IsNullOrWhiteSpace(xpath) ||
                string.IsNullOrWhiteSpace(attributeName)
            )
            {
                return string.Empty;
            }

            string pattern =
                $@"@{Regex.Escape(attributeName)}\s*=\s*[""']([^""']+)[""']";

            Match match = Regex.Match(
                xpath,
                pattern,
                RegexOptions.IgnoreCase
            );

            return match.Success
                ? NormalizeSelector(
                    match.Groups[1].Value
                )
                : string.Empty;
        }

        private static string ExtractXPathClass(
            string xpath
        )
        {
            if (string.IsNullOrWhiteSpace(xpath))
            {
                return string.Empty;
            }

            Match match = Regex.Match(
                xpath,
                @"//([a-zA-Z0-9_.$*]+)",
                RegexOptions.IgnoreCase
            );

            if (!match.Success)
            {
                return string.Empty;
            }

            string className =
                match.Groups[1].Value;

            if (
                className.Equals(
                    "node",
                    StringComparison.OrdinalIgnoreCase
                ) ||
                className.Equals(
                    "*",
                    StringComparison.OrdinalIgnoreCase
                )
            )
            {
                return string.Empty;
            }

            return NormalizeSelector(className);
        }
    }
}
