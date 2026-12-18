namespace GitlabLicenseGenerator.Core.Licensing.Mappers;

public sealed class LicenseJsonConverter : JsonConverter<License>
{
    private const string DateFormat = "yyyy-MM-dd";
    private const string DateTimeFormat = "yyyy-MM-ddTHH:mm:sszzz";

    private static readonly FrozenSet<string> KnownLicenseFields = new HashSet<string>(StringComparer.Ordinal)
    {
        "version", "licensee", "issued_at", "expires_at", "notify_admins_at", "notify_users_at", "block_changes_at",
        "next_sync_at", "last_synced_at", "activated_at", "cloud_licensing_enabled", "offline_cloud_licensing_enabled",
        "auto_renew_enabled", "seat_reconciliation_enabled", "operational_metrics_enabled", "contract_overages_allowed",
        "generated_from_customers_dot", "generated_from_cancellation", "temporary_extension", "restrictions"
    }.ToFrozenSet(StringComparer.Ordinal);

    private static readonly FrozenSet<string> KnownRestrictionFields = new HashSet<string>(StringComparer.Ordinal)
    {
        "plan", "active_user_count", "id", "previous_user_count", "trueup_quantity", "trueup_from", "trueup_to",
        "trueup_period_seat_count", "subscription_id", "subscription_name", "trial", "reconciliation_completed",
        "add_ons", "add_on_products"
    }.ToFrozenSet(StringComparer.Ordinal);

    private static readonly FrozenSet<string> KnownAddOnPurchaseFields = new HashSet<string>(StringComparer.Ordinal)
    {
        "quantity", "started_on", "expires_on", "purchase_xid", "trial"
    }.ToFrozenSet(StringComparer.Ordinal);

    public override void Write(Utf8JsonWriter writer, License value, JsonSerializerOptions options)
    {
        writer.WriteStartObject();

        writer.WriteNumber("version", value.Version);

        writer.WritePropertyName("licensee");
        JsonSerializer.Serialize(writer, value.Licensee, options);

        if (value.StartsAt is { } startsAt)
            writer.WriteString("issued_at", startsAt.ToString(DateFormat, CultureInfo.InvariantCulture));

        if (value.WillExpire)
            writer.WriteString("expires_at", value.ExpiresAt!.Value.ToString(DateFormat, CultureInfo.InvariantCulture));

        if (value.WillNotifyAdmins)
            writer.WriteString("notify_admins_at",
                value.NotifyAdminsAt!.Value.ToString(DateFormat, CultureInfo.InvariantCulture));

        if (value.WillNotifyUsers)
            writer.WriteString("notify_users_at",
                value.NotifyUsersAt!.Value.ToString(DateFormat, CultureInfo.InvariantCulture));

        if (value.WillBlockChanges)
            writer.WriteString("block_changes_at",
                value.BlockChangesAt!.Value.ToString(DateFormat, CultureInfo.InvariantCulture));

        if (value.WillSync)
        {
            writer.WriteString("next_sync_at",
                value.NextSyncAt!.Value.ToString(DateTimeFormat, CultureInfo.InvariantCulture));
            if (value.LastSyncedAt is { } lastSyncedAt)
                writer.WriteString("last_synced_at",
                    lastSyncedAt.ToString(DateTimeFormat, CultureInfo.InvariantCulture));
        }

        if (value.Activated)
            writer.WriteString("activated_at",
                value.ActivatedAt!.Value.ToString(DateTimeFormat, CultureInfo.InvariantCulture));

        writer.WriteBoolean("cloud_licensing_enabled", value.CloudLicensingEnabled);
        writer.WriteBoolean("offline_cloud_licensing_enabled", value.OfflineCloudLicensingEnabled);
        writer.WriteBoolean("auto_renew_enabled", value.AutoRenewEnabled);
        writer.WriteBoolean("seat_reconciliation_enabled", value.SeatReconciliationEnabled);
        writer.WriteBoolean("operational_metrics_enabled", value.OperationalMetricsEnabled);
        writer.WriteBoolean("contract_overages_allowed", value.ContractOveragesAllowed);
        writer.WriteBoolean("generated_from_customers_dot", value.GeneratedFromCustomersDot);
        writer.WriteBoolean("generated_from_cancellation", value.GeneratedFromCancellation);
        writer.WriteBoolean("temporary_extension", value.TemporaryExtension);

        if (value.Restricted)
        {
            writer.WritePropertyName("restrictions");
            WriteRestrictions(writer, value.Restrictions!);
        }

        WriteUnknownFields(writer, value.UnknownFields, KnownLicenseFields);

        writer.WriteEndObject();
    }

    private static void WriteRestrictions(Utf8JsonWriter writer, LicenseRestrictions restrictions)
    {
        writer.WriteStartObject();
        writer.WriteString("plan", restrictions.Plan);
        if (restrictions.WriteActiveUserCount)
        {
            if (restrictions.ActiveUserCountIsNull)
                writer.WriteNull("active_user_count");
            else
                writer.WriteNumber("active_user_count", restrictions.ActiveUserCount);
        }
        if (restrictions.Id is { } id)
            writer.WriteString("id", id);

        if (restrictions.PreviousUserCount is { } previousUserCount)
            writer.WriteNumber("previous_user_count", previousUserCount);

        if (restrictions.TrueupQuantity is { } trueupQuantity)
            writer.WriteNumber("trueup_quantity", trueupQuantity);

        if (restrictions.TrueupFrom is { } trueupFrom)
            writer.WriteString("trueup_from", trueupFrom.ToString(DateFormat, CultureInfo.InvariantCulture));

        if (restrictions.TrueupTo is { } trueupTo)
            writer.WriteString("trueup_to", trueupTo.ToString(DateFormat, CultureInfo.InvariantCulture));

        if (restrictions.TrueupPeriodSeatCount is { } trueupPeriodSeatCount)
            writer.WriteNumber("trueup_period_seat_count", trueupPeriodSeatCount);

        if (restrictions.SubscriptionId is { } subscriptionId)
            writer.WriteString("subscription_id", subscriptionId);

        if (restrictions.SubscriptionName is { } subscriptionName)
            writer.WriteString("subscription_name", subscriptionName);

        writer.WriteBoolean("trial", restrictions.Trial);
        if (restrictions.WriteReconciliationCompleted)
        {
            if (restrictions.ReconciliationCompletedIsNull)
                writer.WriteNull("reconciliation_completed");
            else
                writer.WriteBoolean("reconciliation_completed", restrictions.ReconciliationCompleted);
        }

        if (restrictions.AddOns.Count > 0)
        {
            writer.WritePropertyName("add_ons");
            writer.WriteStartObject();
            foreach (var (name, count) in restrictions.AddOns)
                writer.WriteNumber(name, count);
            writer.WriteEndObject();
        }

        if (restrictions.AddOnProducts.Count > 0)
        {
            writer.WritePropertyName("add_on_products");
            writer.WriteStartObject();
            foreach (var (name, purchases) in restrictions.AddOnProducts)
            {
                writer.WritePropertyName(name);
                writer.WriteStartArray();
                foreach (var purchase in purchases)
                {
                    writer.WriteStartObject();
                    writer.WriteNumber("quantity", purchase.Quantity);
                    if (purchase.StartedOn is { } startedOn)
                        writer.WriteString("started_on", startedOn.ToString(DateFormat, CultureInfo.InvariantCulture));
                    if (purchase.ExpiresOn is { } expiresOn)
                        writer.WriteString("expires_on", expiresOn.ToString(DateFormat, CultureInfo.InvariantCulture));
                    if (purchase.PurchaseXid is { } purchaseXid)
                        writer.WriteString("purchase_xid", purchaseXid);
                    writer.WriteBoolean("trial", purchase.Trial);
                    WriteUnknownFields(writer, purchase.UnknownFields, KnownAddOnPurchaseFields);
                    writer.WriteEndObject();
                }

                writer.WriteEndArray();
            }

            writer.WriteEndObject();
        }

        foreach (var (feature, count) in restrictions.FeatureUserCounts)
            writer.WriteNumber(feature, count);

        WriteUnknownFields(writer, restrictions.UnknownFields, KnownRestrictionFields);

        writer.WriteEndObject();
    }

    public override License Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        using var document = JsonDocument.ParseValue(ref reader);
        var root = document.RootElement;

        if (root.TryGetProperty("version", out var versionElement)
            && versionElement.ValueKind is not (JsonValueKind.Null or JsonValueKind.False)
            && (versionElement.ValueKind != JsonValueKind.Number
                || !versionElement.TryGetInt32(out var version) || version != 1))
            throw new JsonException("Unsupported license version — only version 1 is supported.");

        var license = new License();

        if (root.TryGetProperty("licensee", out var licenseeElement) &&
            licenseeElement.ValueKind == JsonValueKind.Object)
            foreach (var property in licenseeElement.EnumerateObject())
                if (property.Value.ValueKind == JsonValueKind.String)
                    license.Licensee[property.Name] = property.Value.GetString()!;

        license.StartsAt = ReadDate(root, "issued_at");
        license.ExpiresAt = ReadDate(root, "expires_at");
        license.NotifyAdminsAt = ReadDate(root, "notify_admins_at");
        license.NotifyUsersAt = ReadDate(root, "notify_users_at");
        license.BlockChangesAt = ReadDate(root, "block_changes_at");

        license.NextSyncAt = ReadDateTime(root, "next_sync_at");
        license.LastSyncedAt = ReadDateTime(root, "last_synced_at");
        license.ActivatedAt = ReadDateTime(root, "activated_at");

        license.CloudLicensingEnabled = ReadBool(root, "cloud_licensing_enabled");
        license.OfflineCloudLicensingEnabled = ReadBool(root, "offline_cloud_licensing_enabled");
        license.AutoRenewEnabled = ReadBool(root, "auto_renew_enabled");
        license.SeatReconciliationEnabled = ReadBool(root, "seat_reconciliation_enabled");
        license.OperationalMetricsEnabled = ReadBool(root, "operational_metrics_enabled");
        license.GeneratedFromCustomersDot = ReadBool(root, "generated_from_customers_dot");
        license.GeneratedFromCancellation = ReadBool(root, "generated_from_cancellation");
        license.TemporaryExtension = ReadBool(root, "temporary_extension");

        license.ContractOveragesAllowed = !(root.TryGetProperty("contract_overages_allowed", out var coa)
                                            && coa.ValueKind == JsonValueKind.False);

        if (root.TryGetProperty("restrictions", out var restrictionsElement) &&
            restrictionsElement.ValueKind == JsonValueKind.Object)
            license.Restrictions = ReadRestrictions(restrictionsElement);

        foreach (var property in root.EnumerateObject())
            if (!KnownLicenseFields.Contains(property.Name))
                license.UnknownFields[property.Name] = property.Value.Clone();

        return license;
    }

    private static LicenseRestrictions ReadRestrictions(JsonElement element)
    {
        var plan = element.TryGetProperty("plan", out var planElement) && planElement.ValueKind == JsonValueKind.String
            ? planElement.GetString()!
            : string.Empty;

        var activeUserCount = ReadInt(element, "active_user_count") ?? 0;

        var restrictions = new LicenseRestrictions
        {
            Plan = plan,
            ActiveUserCount = activeUserCount,
            Id = ReadString(element, "id"),
            PreviousUserCount = ReadInt(element, "previous_user_count"),
            TrueupQuantity = ReadInt(element, "trueup_quantity"),
            TrueupFrom = ReadDate(element, "trueup_from"),
            TrueupTo = ReadDate(element, "trueup_to"),
            TrueupPeriodSeatCount = ReadInt(element, "trueup_period_seat_count"),
            SubscriptionId = ReadString(element, "subscription_id"),
            SubscriptionName = ReadString(element, "subscription_name"),
            Trial = ReadBool(element, "trial")
        };

        if (!element.TryGetProperty("active_user_count", out var activeUserCountElement))
            restrictions.WriteActiveUserCount = false;
        else if (activeUserCountElement.ValueKind == JsonValueKind.Null)
            restrictions.ActiveUserCountIsNull = true;
        else if (activeUserCountElement.ValueKind != JsonValueKind.Number
                 || !activeUserCountElement.TryGetInt32(out _))
            throw new JsonException("active_user_count must be a 32-bit integer or null.");

        if (!element.TryGetProperty("reconciliation_completed", out var reconciliationElement))
            restrictions.WriteReconciliationCompleted = false;
        else if (reconciliationElement.ValueKind == JsonValueKind.Null)
            restrictions.ReconciliationCompletedIsNull = true;
        else
        {
            if (reconciliationElement.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
                throw new JsonException("reconciliation_completed must be a boolean or null.");
            restrictions.ReconciliationCompleted = reconciliationElement.GetBoolean();
        }

        if (element.TryGetProperty("add_ons", out var addOnsElement) && addOnsElement.ValueKind == JsonValueKind.Object)
            foreach (var addOn in addOnsElement.EnumerateObject())
                if (addOn.Value.ValueKind == JsonValueKind.Number && addOn.Value.TryGetInt32(out var count))
                    restrictions.AddOns[addOn.Name] = count;

        if (element.TryGetProperty("add_on_products", out var addOnProductsElement) &&
            addOnProductsElement.ValueKind == JsonValueKind.Object)
            foreach (var addOnProduct in addOnProductsElement.EnumerateObject())
                restrictions.AddOnProducts[addOnProduct.Name] = ReadAddOnPurchases(addOnProduct.Value);

        foreach (var property in element.EnumerateObject())
        {
            if (KnownRestrictionFields.Contains(property.Name))
                continue;

            if (property.Value.ValueKind == JsonValueKind.Number && property.Value.TryGetInt32(out var count))
                restrictions.FeatureUserCounts[property.Name] = count;
            else
                restrictions.UnknownFields[property.Name] = property.Value.Clone();
        }

        return restrictions;
    }

    private static List<LicenseAddOnPurchase> ReadAddOnPurchases(JsonElement arrayElement)
    {
        List<LicenseAddOnPurchase> purchases = [];
        if (arrayElement.ValueKind != JsonValueKind.Array)
            return purchases;

        foreach (var entry in arrayElement.EnumerateArray())
        {
            if (entry.ValueKind != JsonValueKind.Object)
                continue;

            var purchase = new LicenseAddOnPurchase
            {
                Quantity = ReadInt(entry, "quantity") ?? 0,
                StartedOn = ReadDate(entry, "started_on"),
                ExpiresOn = ReadDate(entry, "expires_on"),
                PurchaseXid = ReadString(entry, "purchase_xid"),
                Trial = ReadBool(entry, "trial")
            };

            foreach (var property in entry.EnumerateObject())
                if (!KnownAddOnPurchaseFields.Contains(property.Name))
                    purchase.UnknownFields[property.Name] = property.Value.Clone();

            purchases.Add(purchase);
        }

        return purchases;
    }

    private static void WriteUnknownFields(
        Utf8JsonWriter writer,
        IReadOnlyDictionary<string, JsonElement> unknownFields,
        FrozenSet<string> knownFieldNames)
    {
        foreach (var (name, value) in unknownFields)
        {
            if (knownFieldNames.Contains(name))
                continue;

            writer.WritePropertyName(name);
            value.WriteTo(writer);
        }
    }

    private static bool ReadBool(JsonElement root, string propertyName)
    {
        return root.TryGetProperty(propertyName, out var element) && element.ValueKind == JsonValueKind.True;
    }

    private static string? ReadString(JsonElement root, string propertyName)
    {
        return root.TryGetProperty(propertyName, out var element) && element.ValueKind == JsonValueKind.String
            ? element.GetString()
            : null;
    }

    private static int? ReadInt(JsonElement root, string propertyName)
    {
        return root.TryGetProperty(propertyName, out var element)
               && element.ValueKind == JsonValueKind.Number
               && element.TryGetInt32(out var value)
            ? value
            : null;
    }

    private static DateOnly? ReadDate(JsonElement root, string propertyName)
    {
        if (!root.TryGetProperty(propertyName, out var element) || element.ValueKind != JsonValueKind.String)
            return null;

        return DateOnly.TryParse(element.GetString(), CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed)
            ? parsed
            : null;
    }

    private static DateTimeOffset? ReadDateTime(JsonElement root, string propertyName)
    {
        if (!root.TryGetProperty(propertyName, out var element) || element.ValueKind != JsonValueKind.String)
            return null;

        return DateTimeOffset.TryParse(element.GetString(), CultureInfo.InvariantCulture, DateTimeStyles.None,
            out var parsed)
            ? parsed
            : null;
    }
}