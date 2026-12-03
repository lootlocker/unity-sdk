using LootLocker.LootLockerEnums;
using System.Collections.Generic;

namespace LootLocker.LootLockerEnums
{
    /// <summary>
    /// Possible entity kinds that catalog entries can have
    /// </summary>
    public enum LootLockerCatalogEntryEntityKind
    {
        asset = 0,
        currency = 1,
        progression_points = 2,
        progression_reset = 3,
        group = 4,
        item_template = 5,
    };
}

namespace LootLocker.Requests
{
    //==================================================
    // Data Definitions
    //==================================================

    /// <summary>
    /// A LootLocker catalog listing, containing entries with prices and entity details.
    /// </summary>
    public class LootLockerCatalog
    {
        /// <summary>
        /// The time when this catalog was created
        /// </summary>
        public string created_at { get; set; }
        /// <summary>
        /// The name of the catalog
        /// </summary>
        public string name { get; set; }
        /// <summary>
        /// The unique identifying key of the catalog
        /// </summary>
        public string key { get; set; }
        /// <summary>
        /// The id of the catalog
        /// </summary>
        public string id { get; set; }
        /// <summary>
        /// The time when this catalog was deleted, should normally be null
        /// </summary>
        public string deleted_at { get; set; }
    }

    /// <summary>
    /// A price entry for a catalog item, specifying the currency amount and display value.
    /// </summary>
    public class LootLockerCatalogEntryPrice
    {
        /// <summary>
        /// The amount (cost) set for this price
        /// </summary>
        public int amount { get; set; }
        /// <summary>
        /// A prettyfied version of the amount to use for display
        /// </summary>
        public string display_amount { get; set; }
        /// <summary>
        /// The short code for the currency this price is in
        /// </summary>
        public string currency_code { get; set; }
        /// <summary>
        /// The name of the currency this price is in
        /// </summary>
        public string currency_name { get; set; }
        /// <summary>
        /// The unique id of this price
        /// </summary>
        public string price_id { get; set; }
        /// <summary>
        /// The unique id of the currency this price is in
        /// </summary>
        public string currency_id { get; set; }
    }

    /// <summary>
    /// Apple App Store listing information for a catalog entry.
    /// </summary>
    public class LootLockerCatalogAppleAppStoreListing
    {
        /// <summary>
        /// The id of the product in Apple App Store that can be purchased and then used to redeem this catalog entry
        /// </summary>
        public string product_id { get; set; }
    }

    /// <summary>
    /// Google Play Store listing information for a catalog entry.
    /// </summary>
    public class LootLockerCatalogGooglePlayStoreListing
    {
        /// <summary>
        /// The id of the product in Google Play Store that can be purchased and then used to redeem this catalog entry
        /// </summary>
        public string product_id { get; set; }
    }

    /// <summary>
    /// A Steam Store price entry specifying currency code and amount for a catalog listing.
    /// </summary>
    public class LootLockerCatalogSteamStoreListingPrice
    {
        /// <summary>
        /// Currency code of the currency to be used for purchasing this listing
        /// </summary>
        public string currency { get; set; }
        /// <summary>
        /// Amount of the base value of the specified currency that this listing costs to purchase
        /// </summary>
        public int amount { get; set; }
    }

    /// <summary>
    /// Steam Store listing information for a catalog entry.
    /// </summary>
    public class LootLockerCatalogSteamStoreListing
    {
        /// <summary>
        /// Description of this listing
        /// </summary>
        public string description { get; set; }
        /// <summary>
        /// List of prices for this listing
        /// </summary>
        public LootLockerCatalogSteamStoreListingPrice[] prices { get; set; }
    }

    /// <summary>
    /// Stripe Store listing information for a catalog entry.
    /// </summary>
    public class LootLockerCatalogStripeStoreListing
    {
        /// <summary>
        /// The currency to use for the purchase
        /// </summary>
        public string currency { get; set; }
        /// <summary>
        /// The amount to charge in the smallest unit of the currency (e.g. cents for USD)
        /// </summary>
        public int amount { get; set; }
    }

    public class LootLockerCatalogEpicGamesStoreListing
    {
        /// <summary>
        /// The Epic Games audience item id associated with this listing
        /// </summary>
        public string audience_item_id { get; set; }
    }

    public class LootLockerCatalogPlaystationStoreListing
    {
        /// <summary>
        /// The Playstation entitlement label associated with this listing
        /// </summary>
        public string entitlement_label { get; set; }
    }

    /// <summary>
    /// Xbox Store listing information for a catalog entry.
    /// </summary>
    public class LootLockerCatalogXboxStoreListing
    {
        /// <summary>
        /// The id of the product in Xbox Store that can be purchased and then used to redeem this catalog entry
        /// </summary>
        public string product_id { get; set; }
    }

    /// <summary>
    /// All store-specific listing information for a catalog entry across supported platforms.
    /// </summary>
    public class LootLockerCatalogEntryListings
    {
        /// <summary>
        /// The listing information (if configured) for Apple App Store
        /// </summary>
        public LootLockerCatalogAppleAppStoreListing apple_app_store { get; set; }
        /// <summary>
        /// The listing information (if configured) for Google Play Store
        /// </summary>
        public LootLockerCatalogGooglePlayStoreListing google_play_store { get; set; }
        /// <summary>
        /// The listing information (if configured) for Steam Store
        /// </summary>
        public LootLockerCatalogSteamStoreListing steam_store { get; set; }
        /// <summary>
        /// The listing information (if configured) for Stripe Store
        /// </summary>
        public LootLockerCatalogStripeStoreListing stripe_store { get; set; }
        /// <summary>
        /// The listing information (if configured) for Epic Games Store
        /// </summary>
        public LootLockerCatalogEpicGamesStoreListing epic_games_store { get; set; }
        /// <summary>
        /// The listing information (if configured) for Playstation Store
        /// </summary>
        public LootLockerCatalogPlaystationStoreListing playstation_store { get; set; }
        /// <summary>
        /// The listing information (if configured) for Xbox Store
        /// </summary>
        public LootLockerCatalogXboxStoreListing xbox_store { get; set; }
    }

    /// <summary>
    /// Class to help simply getting item details
    /// </summary>
    public class LootLockerItemDetailsKey
    {
        /// <summary>
        /// The id of a catalog listing
        /// </summary>
        public string catalog_listing_id { get; set; }
        /// <summary>
        /// The id of the item
        /// </summary>
        public string item_id { get; set; }

        public override int GetHashCode()
        {
            return catalog_listing_id.GetHashCode() + item_id.GetHashCode();
        }

        public override bool Equals(object obj)
        {
            return obj.GetHashCode() == GetHashCode();
        }
    }

    /// <summary>
    /// Class to help getting asset item details including variation and rental option IDs
    /// </summary>
    public class LootLockerAssetItemDetailsKey
    {
        /// <summary>
        /// The id of a catalog listing
        /// </summary>
        public string catalog_listing_id { get; set; }
        /// <summary>
        /// The id of the item
        /// </summary>
        public string item_id { get; set; }
        /// <summary>
        /// The id of the specific variation of this asset that this refers to
        /// </summary>
        public string variation_id { get; set; }
        /// <summary>
        /// The id of the specific rental option of this asset that this refers to
        /// </summary>
        public string rental_option_id { get; set; }

        public override int GetHashCode()
        {
            return catalog_listing_id.GetHashCode() + item_id.GetHashCode() + 
                   (variation_id?.GetHashCode() ?? 0) + (rental_option_id?.GetHashCode() ?? 0);
        }

        public override bool Equals(object obj)
        {
            if (obj is LootLockerAssetItemDetailsKey other)
            {
                return catalog_listing_id == other.catalog_listing_id &&
                       item_id == other.item_id &&
                       variation_id == other.variation_id &&
                       rental_option_id == other.rental_option_id;
            }
            return false;
        }

        public LootLockerAssetItemDetailsKey()
        {
        }

        public LootLockerAssetItemDetailsKey(string catalogListingId, string itemId, string variationId, string rentalOptionId)
        {
            catalog_listing_id = catalogListingId;
            item_id = itemId;
            variation_id = variationId;
            rental_option_id = rentalOptionId;
        }

        public LootLockerAssetItemDetailsKey(LootLockerItemDetailsKey key)
        {
            catalog_listing_id = key.catalog_listing_id;
            item_id = key.item_id;
        }
    }

    /// <summary>
    /// A single entry in a LootLocker catalog, combining entity metadata with prices and store listings.
    /// </summary>
    public class LootLockerCatalogEntry
    {
        /// <summary>
        /// The time when this catalog entry was created
        /// </summary>
        public string created_at { get; set; }
        /// <summary>
        /// All the listings configured for this catalog entry
        /// </summary>
        public LootLockerCatalogEntryListings listings { get; set; }
        /// <summary>
        /// The kind of entity that this entry is. This signifies in which lookup structure to find the details of this entry by using the catalog_listing_id.
        /// </summary>
        public LootLockerCatalogEntryEntityKind entity_kind { get; set; }
        /// <summary>
        /// The name of this entity
        /// </summary>
        public string entity_name { get; set; }
        /// <summary>
        /// A list of prices for this catalog entry
        /// </summary>
        public LootLockerCatalogEntryPrice[] prices { get; set; }
        /// <summary>
        /// The unique id of the entity that this entry refers to.
        /// </summary>
        public string entity_id { get; set; }
        /// <summary>
        /// A unique listing id for this entry in this catalog, grouping the entity and the prices. This is the key you use to look up details about the entity in the structure signified by the entity_kind.
        /// </summary>
        public string catalog_listing_id { get; set; }
        /// <summary>
        /// Whether this entry is currently purchasable
        /// </summary>
        public bool purchasable { get; set; }
        /// <summary>
        /// Whether this entry is refundable. If false, purchases of this entry cannot be refunded.
        /// </summary>
        public bool non_refundable { get; set; }
        /// <summary>
        /// Function to help identify details simpler
        /// </summary>
        /// <returns>The identifier for looking up details</returns>
        public LootLockerItemDetailsKey GetItemDetailsKey()
        {
            return new LootLockerItemDetailsKey { catalog_listing_id = catalog_listing_id, item_id = entity_id };
        }

    }

    /// <summary>
    /// Details about an asset entity referenced by a catalog entry.
    /// </summary>
    public class LootLockerAssetDetails
    {
        /// <summary>
        /// The name of this asset
        /// </summary>
        public string name { get; set; }
        /// <summary>
        /// The id of the specific variation of this asset that this refers to
        /// </summary>
        public string variation_id { get; set; }
        /// <summary>
        /// The id of the specific rental option of this asset that this refers to
        /// </summary>
        public string rental_option_id { get; set; }
        /// <summary>
        /// The legacy id of this asset
        /// </summary>
        public int legacy_id { get; set; }
        /// <summary>
        /// The unique identifying ulid of this asset
        /// </summary>
        public string id { get; set; }
        /// <summary>
        /// The thumbnail for this asset
        /// </summary>
        public string thumbnail { get; set; }
        /// <summary>
        /// The catalog listing id for this asset detail
        /// </summary>
        public string catalog_listing_id { get; set; }
        /// <summary>
        /// Function to help identify details simpler
        /// </summary>
        /// <returns>The identifier for looking up details</returns>
        public LootLockerItemDetailsKey GetItemDetailsKey()
        {
            return new LootLockerItemDetailsKey { catalog_listing_id = catalog_listing_id, item_id = id };
        }
        /// <summary>
        /// Function to help identify asset details including variation and rental options
        /// </summary>
        /// <returns>The identifier for looking up asset details</returns>
        public LootLockerAssetItemDetailsKey GetAssetItemDetailsKey()
        {
            return new LootLockerAssetItemDetailsKey { 
                catalog_listing_id = catalog_listing_id, 
                item_id = id,
                variation_id = variation_id,
                rental_option_id = rental_option_id
            };
        }
    }

    /// <summary>
    /// Details about a progression points entity referenced by a catalog entry.
    /// </summary>
    public class LootLockerProgressionPointDetails
    {
        /// <summary>
        /// The unique key of the progression that this refers to
        /// </summary>
        public string key { get; set; }
        /// <summary>
        /// The name of the progression that this refers to
        /// </summary>
        public string name { get; set; }
        /// <summary>
        /// The amount of points to be added to the progression in question
        /// </summary>
        public int amount { get; set; }
        /// <summary>
        /// The unique id of the progression that this refers to
        /// </summary>
        public string id { get; set; }
        /// <summary>
        /// The catalog listing id for this progression point detail
        /// </summary>
        public string catalog_listing_id { get; set; }
        /// <summary>
        /// Function to help identify details simpler
        /// </summary>
        /// <returns>The identifier for looking up details</returns>
        public LootLockerItemDetailsKey GetItemDetailsKey()
        {
            return new LootLockerItemDetailsKey { catalog_listing_id = catalog_listing_id, item_id = id };
        }
    }

    /// <summary>
    /// Details about a progression reset entity referenced by a catalog entry.
    /// </summary>
    public class LootLockerProgressionResetDetails
    {
        /// <summary>
        /// The unique key of the progression that this refers to
        /// </summary>
        public string key { get; set; }
        /// <summary>
        /// The name of the progression that this refers to
        /// </summary>
        public string name { get; set; }
        /// <summary>
        /// The unique id of the progression that this refers to
        /// </summary>
        public string id { get; set; }
        /// <summary>
        /// The catalog listing id for this progression reset detail
        /// </summary>
        public string catalog_listing_id { get; set; }
        /// <summary>
        /// Function to help identify details simpler
        /// </summary>
        /// <returns>The identifier for looking up details</returns>
        public LootLockerItemDetailsKey GetItemDetailsKey()
        {
            return new LootLockerItemDetailsKey { catalog_listing_id = catalog_listing_id, item_id = id };
        }
    }

    /// <summary>
    /// Details about a currency entity referenced by a catalog entry.
    /// </summary>
    public class LootLockerCurrencyDetails
    {
        /// <summary>
        /// The name of the currency that this refers to
        /// </summary>
        public string name { get; set; }
        /// <summary>
        /// The unique code of the currency that this refers to
        /// </summary>
        public string code { get; set; }
        /// <summary>
        /// The amount of this currency to be awarded
        /// </summary>
        public string amount { get; set; }
        /// <summary>
        /// 
        /// The unique id of the currency that this refers to
        /// </summary>
        public string id { get; set; }

        /// <summary>
        /// The catalog listing id for this currency detail
        /// </summary>
        public string catalog_listing_id { get; set; }

        /// <summary>
        /// Function to help identify details simpler
        /// </summary>
        /// <returns>The identifier for looking up details</returns>
        public LootLockerItemDetailsKey GetItemDetailsKey()
        {
            return new LootLockerItemDetailsKey { catalog_listing_id = catalog_listing_id, item_id = id };
        }
    }

    /// <summary>
    /// Details about an item template entity referenced by a catalog entry.
    /// </summary>
    public class LootLockerItemTemplateDetails
    {
        /// <summary>
        /// The name of this item template
        /// </summary>
        public string name { get; set; }
        /// <summary>
        /// The type of the item (instanced or stackable)
        /// </summary>
        public LootLockerItemType item_type { get; set; }
        /// <summary>
        /// True if the item can be consumed by the player
        /// </summary>
        public bool consumable { get; set; }
        /// <summary>
        /// The unique identifying ulid of this item template
        /// </summary>
        public string id { get; set; }
        /// <summary>
        /// The catalog listing id for this item template detail
        /// </summary>
        public string catalog_listing_id { get; set; }

        /// <summary>
        /// Function to help identify details simpler
        /// </summary>
        /// <returns>The identifier for looking up details</returns>
        public LootLockerItemDetailsKey GetItemDetailsKey()
        {
            return new LootLockerItemDetailsKey { catalog_listing_id = catalog_listing_id, item_id = id };
        }
    }

    public class LootLockerGroupAssociation
    {
        /// <summary>
        /// The kind of reward, (asset / currency / group / progression points / progression reset).
        /// </summary>
        public LootLockerCatalogEntryEntityKind kind { get; set; }

        /// <summary>
        /// The unique id of the group that this refers to
        /// </summary>
        public string id { get; set; }

        /// <summary>
        /// The catalog listing id for this group detail.
        /// </summary>
        public string catalog_listing_id { get; set; }

        /// <summary>
        /// Function to help identify details simpler
        /// </summary>
        /// <returns>The identifier for looking up details</returns>
        public LootLockerItemDetailsKey GetItemDetailsKey()
        {
            return new LootLockerItemDetailsKey { catalog_listing_id = catalog_listing_id, item_id = id };
        }
    }

    public class LootLockerGroupMetadata
    {
        /// <summary>
        /// The Key of a metadata
        /// </summary>
        public string key { get; set; }
        /// <summary>
        /// the Value of a metadata
        /// </summary>
        public string value { get; set; }
    }

    public class LootLockerInlinedGroupDetails : LootLockerGroupDetails
    {
        public List<LootLockerAssetDetails> assetDetails { get; set; } = new List<LootLockerAssetDetails>();
        public List<LootLockerCurrencyDetails> currencyDetails { get; set; } = new List<LootLockerCurrencyDetails>();
        public List<LootLockerProgressionPointDetails> progressionPointDetails { get; set; } = new List<LootLockerProgressionPointDetails>();
        public List<LootLockerProgressionResetDetails> progressionResetDetails { get; set; } = new List<LootLockerProgressionResetDetails>();
        public List<LootLockerItemTemplateDetails> itemTemplateDetails { get; set; } = new List<LootLockerItemTemplateDetails>();
    }

    public class LootLockerGroupDetails
    {
        /// <summary>
        /// The name of the Group.
        /// </summary>
        public string name { get; set; }

        /// <summary>
        /// The description of the Group.
        /// </summary>
        public string description { get; set; }

        /// <summary>
        /// The metadata for the Group reward.
        /// </summary>
        [System.Obsolete("Deprecated: This field was never used and will be removed")] // Deprecation date 2026-06-30
        public LootLockerGroupMetadata[] metadata { get; set; }

        /// <summary>
        /// The ID of the reward.
        /// </summary>
        public string id { get; set; }

        /// <summary>
        /// The catalog listing id for this group detail.
        /// </summary>
        public string catalog_listing_id { get; set; }

        /// <summary>
        /// The associations for the Group reward.
        /// </summary>
        public LootLockerGroupAssociation[] associations { get; set; }

        /// <summary>
        /// Function to help identify details simpler
        /// </summary>
        /// <returns>The identifier for looking up details</returns>
        public LootLockerItemDetailsKey GetItemDetailsKey()
        {
            return new LootLockerItemDetailsKey { catalog_listing_id = catalog_listing_id, item_id = id };
        }

    }

    /// <summary>
    /// Optional includes configuration for catalog items lookup.
    /// </summary>
    public class LootLockerCatalogItemsIncludes
    {
        /// <summary>
        /// Metadata include configuration. If null, metadata is not included.
        /// </summary>
        public LootLockerMetadataInclude metadata { get; set; }
    }

    /// <summary>
    /// Metadata include configuration. Specify all: true or specific keys.
    /// </summary>
    public class LootLockerMetadataInclude
    {
        /// <summary>
        /// If true, all metadata entries for the item are returned.
        /// </summary>
        public bool all { get; set; }

        /// <summary>
        /// Specific metadata key names to filter by. Only used when all is false.
        /// </summary>
        public string[] keys { get; set; }
    }

    /// <summary>
    /// A group association with the entity detail inlined directly.
    /// </summary>
    public class LootLockerInlinedGroupAssociation
    {
        /// <summary>
        /// The entity kind of this association (asset, currency, progression_points, progression_reset)
        /// </summary>
        public LootLockerCatalogEntryEntityKind kind { get; set; }
        /// <summary>
        /// The unique id of the entity
        /// </summary>
        public string id { get; set; }
        /// <summary>
        /// The catalog listing id for this association
        /// </summary>
        public string catalog_listing_id { get; set; }
        /// <summary>
        /// Asset details inlined, populated when kind is asset
        /// </summary>
        public LootLockerAssetDetails asset_detail { get; set; }
        /// <summary>
        /// Currency details inlined, populated when kind is currency
        /// </summary>
        public LootLockerCurrencyDetails currency_detail { get; set; }
        /// <summary>
        /// Progression point details inlined, populated when kind is progression_points
        /// </summary>
        public LootLockerProgressionPointDetails progression_point_detail { get; set; }
        /// <summary>
        /// Progression reset details inlined, populated when kind is progression_reset
        /// </summary>
        public LootLockerProgressionResetDetails progression_reset_detail { get; set; }
        /// <summary>
        /// Item template details inlined, populated when kind is item_template
        /// </summary>
        public LootLockerItemTemplateDetails item_template_detail { get; set; }
    }

    /// <summary>
    /// A catalog entry with entity details inlined directly. Used by the GetCatalogItemsByID endpoint.
    /// </summary>
    public class LootLockerListCatalogItemsByIdEntry : LootLockerCatalogEntry
    {
        /// <summary>
        /// Asset details inlined, non-null when entity_kind is asset
        /// </summary>
        public LootLockerAssetDetails asset_detail { get; set; }
        /// <summary>
        /// Currency details inlined, non-null when entity_kind is currency
        /// </summary>
        public LootLockerCurrencyDetails currency_detail { get; set; }
        /// <summary>
        /// Progression point details inlined, non-null when entity_kind is progression_points
        /// </summary>
        public LootLockerProgressionPointDetails progression_point_detail { get; set; }
        /// <summary>
        /// Progression reset details inlined, non-null when entity_kind is progression_reset
        /// </summary>
        public LootLockerProgressionResetDetails progression_reset_detail { get; set; }
        /// <summary>
        /// Group details inlined, non-null when entity_kind is group
        /// </summary>
        public LootLockerInlinedGroupDetailsWithAssociations group_detail { get; set; }
        /// <summary>
        /// Item template details inlined, non-null when entity_kind is item_template
        /// </summary>
        public LootLockerItemTemplateDetails item_template_detail { get; set; }
        /// <summary>
        /// Metadata entries. Populated when includes.metadata is set.
        /// </summary>
        public LootLockerMetadataEntry[] metadata { get; set; }
    }

    /// <summary>
    /// Describes why a specific catalog_listing_id could not be resolved.
    /// </summary>
    public class LootLockerListCatalogItemsByIdError
    {
        /// <summary>
        /// The catalog_listing_id that failed
        /// </summary>
        public string id { get; set; }

        /// <summary>
        /// The reason: "not_found"
        /// </summary>
        public string reason { get; set; }
    }

    /// <summary>
    /// Group detail used by the ListCatalogItemsById endpoint, where association details are
    /// inlined directly into each association entry by the backend.
    /// </summary>
    public class LootLockerInlinedGroupDetailsWithAssociations
    {
        /// <summary>
        /// The name of the Group.
        /// </summary>
        public string name { get; set; }
        /// <summary>
        /// The description of the Group.
        /// </summary>
        public string description { get; set; }
        /// <summary>
        /// The ID of the reward.
        /// </summary>
        public string id { get; set; }
        /// <summary>
        /// The catalog listing id for this group detail.
        /// </summary>
        public string catalog_listing_id { get; set; }
        /// <summary>
        /// Associations with entity details inlined directly. Each association's detail
        /// field (asset_detail, currency_detail, etc.) is populated based on its kind.
        /// </summary>
        public LootLockerInlinedGroupAssociation[] associations { get; set; }
    }

    //==================================================
    // Request Definitions
    //==================================================

    /// <summary>
    /// Request body for looking up catalog items by their catalog_listing_ids. Cross-catalog supported.
    /// </summary>
    public class LootLockerListCatalogItemsByIdRequest
    {
        /// <summary>
        /// Array of catalog_listing_id strings to look up (max 100)
        /// </summary>
        public string[] ids { get; set; }

        /// <summary>
        /// Optional includes configuration to control what additional data is returned
        /// </summary>
        public LootLockerCatalogItemsIncludes includes { get; set; }
    }

    //==================================================
    // Response Definitions
    //==================================================

    /// <summary>
    /// Response for the GetCatalogItemsByID endpoint.
    /// Contains catalog entries with entity details and metadata inlined directly.
    /// On partial success, errors describes which IDs could not be resolved and why.
    /// </summary>
    public class LootLockerListCatalogItemsByIdResponse : LootLockerResponse
    {
        /// <summary>
        /// Array of inlined catalog entries matching the successfully resolved IDs
        /// </summary>
        public LootLockerListCatalogItemsByIdEntry[] items { get; set; }

        /// <summary>
        /// Errors for IDs that could not be resolved. Omitted when all IDs succeeded.
        /// </summary>
        public LootLockerListCatalogItemsByIdError[] errors { get; set; }
    }

    /// <summary>
    /// Response containing a list of all catalogs available for the game.
    /// </summary>
    public class LootLockerListCatalogsResponse : LootLockerResponse
    {
        /// <summary>
        /// A list of the prices for the game
        /// </summary>
        public LootLockerCatalog[] catalogs { get; set; }
    }

    /// <summary>
    /// Response containing a catalog's entries and all associated entity detail lookup maps.
    /// </summary>
    public class LootLockerListCatalogPricesResponse : LootLockerResponse
    {
        /// <summary>
        /// Details about the catalog that the prices is in
        /// </summary>
        public LootLockerCatalog catalog { get; set; }

        /// <summary>
        /// A list of entries available in this catalog
        /// </summary>
        public LootLockerCatalogEntry[] entries { get; set; }

        /// <summary>
        /// Lookup map for details about entities of entity type assets
        /// If the asset in question has variations or rental options, those will be in the optional_asset_detail_variants structure instead
        /// </summary>
        public Dictionary<LootLockerItemDetailsKey, LootLockerAssetDetails> asset_details { get; set; }

        /// <summary>
        /// This is a list of potentially matching asset details for this catalog entry, in case there are multiple variations / rental options
        /// Asset Variations and Rental Options are deprecated features, this is added for backward compatibility only
        /// </summary>
        public Dictionary<LootLockerAssetItemDetailsKey, LootLockerAssetDetails> optional_asset_detail_variants { get; set; }

        /// <summary>
        /// Lookup map for details about entities of entity type progression_points
        /// </summary>
        public Dictionary<LootLockerItemDetailsKey, LootLockerProgressionPointDetails> progression_points_details
        {
            get;
            set;
        }

        /// <summary>
        /// Lookup map for details about entities of entity type progression_reset
        /// </summary>
        public Dictionary<LootLockerItemDetailsKey, LootLockerProgressionResetDetails> progression_resets_details
        {
            get;
            set;
        }

        /// <summary>
        /// Lookup map for details about entities of entity type currency
        /// </summary>
        public Dictionary<LootLockerItemDetailsKey, LootLockerCurrencyDetails> currency_details { get; set; }

        /// <summary>
        /// Lookup map for details about entities of entity type group
        /// </summary>
        public Dictionary<LootLockerItemDetailsKey, LootLockerGroupDetails> group_details { get; set; }

        /// <summary>
        /// Lookup map for details about entities of entity type item_template
        /// </summary>
        public Dictionary<LootLockerItemDetailsKey, LootLockerItemTemplateDetails> item_template_details { get; set; }

        /// <summary>
        /// Pagination data to use for subsequent requests
        /// </summary>
        public LootLockerPaginationResponse<string> pagination { get; set; }

        public void AppendCatalogItems(LootLockerListCatalogPricesResponse catalogPrices)
        {
            var concatenatedArray = new LootLockerCatalogEntry[entries.Length + catalogPrices.entries.Length];
            entries.CopyTo(concatenatedArray, 0);
            catalogPrices.entries.CopyTo(concatenatedArray, entries.Length);
            pagination.total = catalogPrices.pagination.total;
            pagination.next_cursor = catalogPrices.pagination.next_cursor;

            asset_details = MergeDetails(asset_details, catalogPrices.asset_details);

            // Also append asset detail variants if they exist
            if (catalogPrices.optional_asset_detail_variants != null)
            {
                if (optional_asset_detail_variants == null)
                {
                    optional_asset_detail_variants = new Dictionary<LootLockerAssetItemDetailsKey, LootLockerAssetDetails>();
                }
                foreach (var assetDetailVariant in catalogPrices.optional_asset_detail_variants)
                {
                    optional_asset_detail_variants.Add(assetDetailVariant.Key, assetDetailVariant.Value);
                }
            }

            progression_points_details = MergeDetails(progression_points_details, catalogPrices.progression_points_details);
            progression_resets_details = MergeDetails(progression_resets_details, catalogPrices.progression_resets_details);
            currency_details = MergeDetails(currency_details, catalogPrices.currency_details);
            group_details = MergeDetails(group_details, catalogPrices.group_details);
            item_template_details = MergeDetails(item_template_details, catalogPrices.item_template_details);

        }

        /// <summary>
        /// Merges one page's detail lookup into the accumulated one. Either side may be
        /// null: a page containing no entries of a given kind deserializes that lookup as
        /// null, and the accumulated lookup is only created once a page contributes to it.
        /// </summary>
        private static Dictionary<TKey, TValue> MergeDetails<TKey, TValue>(
            Dictionary<TKey, TValue> accumulated,
            Dictionary<TKey, TValue> page)
        {
            if (page == null || page.Count == 0)
            {
                return accumulated;
            }

            if (accumulated == null)
            {
                accumulated = new Dictionary<TKey, TValue>();
            }

            foreach (var detail in page)
            {
                accumulated[detail.Key] = detail.Value;
            }

            return accumulated;
        }

        public LootLockerListCatalogPricesResponse() { }

        /// This is the way that the response actually looks, but we don't want to expose it, hence the conversion
        private class LootLockerListCatalogItemsWithArraysResponse : LootLockerResponse
        {
            public LootLockerCatalog catalog { get; set; }
            public LootLockerCatalogEntry[] entries { get; set; }
            public LootLockerAssetDetails[] assets_details { get; set; }
            public LootLockerProgressionPointDetails[] progression_points_details { get; set; }
            public LootLockerProgressionResetDetails[] progression_resets_details { get; set; }
            public LootLockerCurrencyDetails[] currency_details { get; set; }
            public LootLockerGroupDetails[] group_details { get; set; }
            public LootLockerItemTemplateDetails[] item_template_details { get; set; }
            public LootLockerPaginationResponse<string> pagination { get; set; }
        }

        public LootLockerListCatalogPricesResponse(LootLockerResponse serverResponse)
        {
            LootLockerListCatalogItemsWithArraysResponse parsedResponse =
                Deserialize<LootLockerListCatalogItemsWithArraysResponse>(serverResponse);
            success = parsedResponse.success;
            statusCode = parsedResponse.statusCode;
            text = parsedResponse.text;
            errorData = parsedResponse.errorData;
            if (!success)
            {
                return;
            }

            catalog = parsedResponse.catalog;
            entries = parsedResponse.entries;
            pagination = parsedResponse.pagination;

            if (parsedResponse.assets_details != null && parsedResponse.assets_details.Length > 0)
            {
                asset_details = new Dictionary<LootLockerItemDetailsKey, LootLockerAssetDetails>();
                optional_asset_detail_variants = new Dictionary<LootLockerAssetItemDetailsKey, LootLockerAssetDetails>();
                
                foreach (var detail in parsedResponse.assets_details)
                {
                    if (detail == null)
                        continue;
                    if (!string.IsNullOrEmpty(detail.variation_id) || !string.IsNullOrEmpty(detail.rental_option_id))
                    {
                        // Populate for backward compatibility
                        optional_asset_detail_variants[detail.GetAssetItemDetailsKey()] = detail;
                        continue;
                    }
                    else
                    {
                        asset_details[detail.GetItemDetailsKey()] = detail;
                    }
                }
            }

            if (parsedResponse.progression_points_details != null &&
                parsedResponse.progression_points_details.Length > 0)
            {
                progression_points_details = new Dictionary<LootLockerItemDetailsKey, LootLockerProgressionPointDetails>();
                foreach (var detail in parsedResponse.progression_points_details)
                {
                    progression_points_details[detail.GetItemDetailsKey()] = detail;
                }
            }

            if (parsedResponse.progression_resets_details != null &&
                parsedResponse.progression_resets_details.Length > 0)
            {
                progression_resets_details = new Dictionary<LootLockerItemDetailsKey, LootLockerProgressionResetDetails>();
                foreach (var detail in parsedResponse.progression_resets_details)
                {
                    progression_resets_details[detail.GetItemDetailsKey()] = detail;
                }
            }

            if (parsedResponse.currency_details != null && parsedResponse.currency_details.Length > 0)
            {
                currency_details = new Dictionary<LootLockerItemDetailsKey, LootLockerCurrencyDetails>();
                foreach (var detail in parsedResponse.currency_details)
                {
                    currency_details[detail.GetItemDetailsKey()] = detail;
                }
            }

            if (parsedResponse.group_details != null && parsedResponse.group_details.Length > 0)
            {
                group_details = new Dictionary<LootLockerItemDetailsKey, LootLockerGroupDetails>();
                foreach (var detail in parsedResponse.group_details)
                {
                    group_details[detail.GetItemDetailsKey()] = detail;
                }
            }

            if (parsedResponse.item_template_details != null && parsedResponse.item_template_details.Length > 0)
            {
                item_template_details = new Dictionary<LootLockerItemDetailsKey, LootLockerItemTemplateDetails>();
                foreach (var detail in parsedResponse.item_template_details)
                {
                    item_template_details[detail.GetItemDetailsKey()] = detail;
                }
            }
        }

        /// <summary>
        /// A catalog entry with all relevant entity details inlined for convenient access without separate lookup maps.
        /// </summary>
        public class LootLockerInlinedCatalogEntry : LootLockerCatalogEntry
        {

            /// <summary>
            /// Asset details inlined for this catalog entry, will be null if the entity_kind is not asset
            /// </summary>
            public LootLockerAssetDetails asset_details { get; set; }

            /// <summary>
            /// This is a list of potentially matching asset details for this catalog entry, in case there are multiple variations / rental options
            /// Asset Variations and Rental Options are deprecated features, this is added for backward compatibility only
            /// </summary>
            public List<LootLockerAssetDetails> optional_asset_detail_variants { get; set; }

            /// <summary>
            /// Progression point details inlined for this catalog entry, will be null if the entity_kind is not progression_points
            /// </summary>
            public LootLockerProgressionPointDetails progression_point_details { get; set; }

            /// <summary>
            /// Progression reset details inlined for this catalog entry, will be null if the entity_kind is not progression_reset
            /// </summary>
            public LootLockerProgressionResetDetails progression_reset_details { get; set; }

            /// <summary>
            /// Currency details inlined for this catalog entry, will be null if the entity_kind is not currency
            /// </summary>
            public LootLockerCurrencyDetails currency_details { get; set; }

            /// <summary>
            /// Group details inlined for this catalog entry, will be null if the entity_kind is not group
            /// </summary>
            public LootLockerInlinedGroupDetails group_details { get; set; }

            /// <summary>
            /// Item template details inlined for this catalog entry, will be null if the entity_kind is not item_template
            /// </summary>
            public LootLockerItemTemplateDetails item_template_details { get; set; }

            public LootLockerInlinedCatalogEntry(LootLockerCatalogEntry entry, LootLockerListCatalogPricesResponse catalogListing)
            {
                created_at = entry.created_at;
                entity_kind = entry.entity_kind;
                entity_name = entry.entity_name;
                entity_id = entry.entity_id;
                listings = entry.listings;
                prices = entry.prices;
                catalog_listing_id = entry.catalog_listing_id;
                purchasable = entry.purchasable;

                switch (entity_kind)
                {
                    case LootLockerCatalogEntryEntityKind.asset:
                        if (catalogListing.asset_details.ContainsKey(entry.GetItemDetailsKey()))
                        {
                            asset_details = catalogListing.asset_details[entry.GetItemDetailsKey()];
                        }
                        else
                        {
                            optional_asset_detail_variants = new List<LootLockerAssetDetails>();
                            foreach (var optionalAssetDetailVariant in catalogListing.optional_asset_detail_variants)
                            {
                                if (entry.GetItemDetailsKey() == optionalAssetDetailVariant.Value.GetItemDetailsKey())
                                {
                                    optional_asset_detail_variants.Add(optionalAssetDetailVariant.Value);
                                }
                            }
                        }
                        break;
                    case LootLockerCatalogEntryEntityKind.currency:
                        if (catalogListing.currency_details.ContainsKey(entry.GetItemDetailsKey()))
                        {
                            currency_details = catalogListing.currency_details[entry.GetItemDetailsKey()];
                        }
                        break;
                    case LootLockerCatalogEntryEntityKind.progression_points:
                        if (catalogListing.progression_points_details.ContainsKey(entry.GetItemDetailsKey()))
                        {
                            progression_point_details = catalogListing.progression_points_details[entry.GetItemDetailsKey()];
                        }
                        break;
                    case LootLockerCatalogEntryEntityKind.progression_reset:
                        if (catalogListing.progression_resets_details.ContainsKey(entry.GetItemDetailsKey()))
                        {
                            progression_reset_details = catalogListing.progression_resets_details[entry.GetItemDetailsKey()];
                        }
                        break;
                    case LootLockerCatalogEntryEntityKind.item_template:
                        if (catalogListing.item_template_details != null && catalogListing.item_template_details.ContainsKey(entry.GetItemDetailsKey()))
                        {
                            item_template_details = catalogListing.item_template_details[entry.GetItemDetailsKey()];
                        }
                        break;
                    case LootLockerCatalogEntryEntityKind.group:
                        if (!catalogListing.group_details.ContainsKey(entry.GetItemDetailsKey()))
                            break;

                        var catalogLevelGroup = catalogListing.group_details[entry.GetItemDetailsKey()];

                        LootLockerInlinedGroupDetails inlinedGroupDetails = new LootLockerInlinedGroupDetails();

                        inlinedGroupDetails.name = catalogLevelGroup.name;
                        inlinedGroupDetails.description = catalogLevelGroup.description;
                        inlinedGroupDetails.id = catalogLevelGroup.id;
                        inlinedGroupDetails.associations = catalogLevelGroup.associations;

                        Dictionary<LootLockerAssetItemDetailsKey, bool> processedOptionalAssetDetails = new Dictionary<LootLockerAssetItemDetailsKey, bool>();
                        foreach (var association in catalogLevelGroup.associations)
                        {
                            switch (association.kind)
                            {
                                case LootLockerCatalogEntryEntityKind.asset:
                                    if (catalogListing.asset_details.ContainsKey(association.GetItemDetailsKey()))
                                    {
                                        inlinedGroupDetails.assetDetails.Add(catalogListing.asset_details[association.GetItemDetailsKey()]);
                                    }
                                    else
                                    {
                                        foreach (var optionalAssetDetailVariant in catalogListing.optional_asset_detail_variants)
                                        {
                                            if(processedOptionalAssetDetails.ContainsKey(optionalAssetDetailVariant.Key))
                                                continue;
                                            if (association.GetItemDetailsKey() == optionalAssetDetailVariant.Value.GetItemDetailsKey())
                                            {
                                                inlinedGroupDetails.assetDetails.Add(optionalAssetDetailVariant.Value);
                                                processedOptionalAssetDetails[optionalAssetDetailVariant.Key] = true;
                                            }
                                        }
                                    }
                                    break;
                                case LootLockerCatalogEntryEntityKind.item_template:
                                    if (catalogListing.item_template_details != null && catalogListing.item_template_details.ContainsKey(association.GetItemDetailsKey()))
                                    {
                                        inlinedGroupDetails.itemTemplateDetails.Add(catalogListing.item_template_details[association.GetItemDetailsKey()]);
                                    }
                                    break;
                                case LootLockerCatalogEntryEntityKind.progression_points:
                                    if (catalogListing.progression_points_details.ContainsKey(association.GetItemDetailsKey()))
                                    {
                                        inlinedGroupDetails.progressionPointDetails.Add(catalogListing.progression_points_details[association.GetItemDetailsKey()]);
                                    }
                                    break;
                                case LootLockerCatalogEntryEntityKind.progression_reset:
                                    if (catalogListing.progression_resets_details.ContainsKey(association.GetItemDetailsKey()))
                                    {
                                        inlinedGroupDetails.progressionResetDetails.Add(catalogListing.progression_resets_details[association.GetItemDetailsKey()]);
                                    }
                                    break;
                                case LootLockerCatalogEntryEntityKind.currency:
                                    if (catalogListing.currency_details.ContainsKey(association.GetItemDetailsKey()))
                                    {
                                        inlinedGroupDetails.currencyDetails.Add(catalogListing.currency_details[association.GetItemDetailsKey()]);
                                    }
                                    break;
                                case LootLockerCatalogEntryEntityKind.group:
                                default:
                                    break;
                            }
                        }

                        group_details = inlinedGroupDetails;

                        break;
                    default:
                        break;
                }

            }
        }

        /// <summary>
        /// Get all the entries with details inlined into the entries themselves
        /// </summary>
        public LootLockerInlinedCatalogEntry[] GetLootLockerInlinedCatalogEntries()
        {
            List<LootLockerInlinedCatalogEntry> inlinedEntries = new List<LootLockerInlinedCatalogEntry>();
            foreach (var lootLockerCatalogEntry in entries)
            {
                inlinedEntries.Add(new LootLockerInlinedCatalogEntry(
                    lootLockerCatalogEntry,
                    this
                    ));
            }
            return inlinedEntries.ToArray();
        }
    }

    /// <summary>
    /// Response (v2) containing a catalog's entries and all associated entity detail lookup maps.
    /// </summary>
    public class LootLockerListCatalogPricesV2Response : LootLockerResponse
    {
        /// <summary>
        /// Details about the catalog that the prices is in
        /// </summary>
        public LootLockerCatalog catalog { get; set; }

        /// <summary>
        /// A list of entries available in this catalog
        /// </summary>
        public LootLockerCatalogEntry[] entries { get; set; }

        /// <summary>
        /// Lookup map for details about entities of entity type assets
        /// If the asset in question has variations or rental options, those will be in the optional_asset_detail_variants structure instead
        /// </summary>
        public Dictionary<LootLockerItemDetailsKey, LootLockerAssetDetails> asset_details { get; set; }

        /// <summary>
        /// This is a list of potentially matching asset details for this catalog entry, in case there are multiple variations / rental options
        /// Asset Variations and Rental Options are deprecated features, this is added for backward compatibility only
        /// </summary>
        public Dictionary<LootLockerAssetItemDetailsKey, LootLockerAssetDetails> optional_asset_detail_variants { get; set; }

        /// <summary>
        /// Lookup map for details about entities of entity type progression_points
        /// </summary>
        public Dictionary<LootLockerItemDetailsKey, LootLockerProgressionPointDetails> progression_points_details
        {
            get;
            set;
        }

        /// <summary>
        /// Lookup map for details about entities of entity type progression_reset
        /// </summary>
        public Dictionary<LootLockerItemDetailsKey, LootLockerProgressionResetDetails> progression_resets_details
        {
            get;
            set;
        }

        /// <summary>
        /// Lookup map for details about entities of entity type currency
        /// </summary>
        public Dictionary<LootLockerItemDetailsKey, LootLockerCurrencyDetails> currency_details { get; set; }

        /// <summary>
        /// Lookup map for details about entities of entity type group
        /// </summary>
        public Dictionary<LootLockerItemDetailsKey, LootLockerGroupDetails> group_details { get; set; }

        /// <summary>
        /// Lookup map for details about entities of entity type item_template
        /// </summary>
        public Dictionary<LootLockerItemDetailsKey, LootLockerItemTemplateDetails> item_template_details { get; set; }

        /// <summary>
        /// Pagination data to use for subsequent requests
        /// </summary>
        public LootLockerExtendedPagination pagination { get; set; }

        public void AppendCatalogItems(LootLockerListCatalogPricesV2Response catalogPrices)
        {
            var concatenatedArray = new LootLockerCatalogEntry[entries.Length + catalogPrices.entries.Length];
            entries.CopyTo(concatenatedArray, 0);
            catalogPrices.entries.CopyTo(concatenatedArray, entries.Length);
            pagination.total = catalogPrices.pagination.total;
            pagination.offset = catalogPrices.pagination.offset;
            pagination.per_page = catalogPrices.pagination.per_page;
            pagination.last_page = catalogPrices.pagination.last_page;
            pagination.current_page = catalogPrices.pagination.current_page;
            pagination.next_page = catalogPrices.pagination.next_page;
            pagination.prev_page = catalogPrices.pagination.prev_page;
            pagination.errors = catalogPrices.pagination.errors;

            foreach (var assetDetail in catalogPrices.asset_details)
            {
                asset_details.Add(assetDetail.Key, assetDetail.Value);
            }

            // Also append asset detail variants if they exist
            if (catalogPrices.optional_asset_detail_variants != null)
            {
                if (optional_asset_detail_variants == null)
                {
                    optional_asset_detail_variants = new Dictionary<LootLockerAssetItemDetailsKey, LootLockerAssetDetails>();
                }
                foreach (var assetDetailVariant in catalogPrices.optional_asset_detail_variants)
                {
                    optional_asset_detail_variants.Add(assetDetailVariant.Key, assetDetailVariant.Value);
                }
            }

            foreach (var progressionPointDetail in catalogPrices.progression_points_details)
            {
                progression_points_details.Add(progressionPointDetail.Key, progressionPointDetail.Value);
            }

            foreach (var progressionResetDetail in catalogPrices.progression_resets_details)
            {
                progression_resets_details.Add(progressionResetDetail.Key, progressionResetDetail.Value);
            }

            foreach (var currencyDetail in catalogPrices.currency_details)
            {
                currency_details.Add(currencyDetail.Key, currencyDetail.Value);
            }

            foreach (var groupDetail in catalogPrices.group_details)
            {
                group_details.Add(groupDetail.Key, groupDetail.Value);
            }

            if (catalogPrices.item_template_details != null)
            {
                if (item_template_details == null)
                {
                    item_template_details = new Dictionary<LootLockerItemDetailsKey, LootLockerItemTemplateDetails>();
                }
                foreach (var itemTemplateDetail in catalogPrices.item_template_details)
                {
                    item_template_details.Add(itemTemplateDetail.Key, itemTemplateDetail.Value);
                }
            }

        }

        public LootLockerListCatalogPricesV2Response() { }

        /// This is the way that the response actually looks, but we don't want to expose it, hence the conversion
        private class LootLockerListCatalogItemsWithArraysResponse : LootLockerResponse
        {
            public LootLockerCatalog catalog { get; set; }
            public LootLockerCatalogEntry[] entries { get; set; }
            public LootLockerAssetDetails[] assets_details { get; set; }
            public LootLockerProgressionPointDetails[] progression_points_details { get; set; }
            public LootLockerProgressionResetDetails[] progression_resets_details { get; set; }
            public LootLockerCurrencyDetails[] currency_details { get; set; }
            public LootLockerGroupDetails[] group_details { get; set; }
            public LootLockerItemTemplateDetails[] item_template_details { get; set; }
            public LootLockerExtendedPagination pagination { get; set; }
        }

        public LootLockerListCatalogPricesV2Response(LootLockerResponse serverResponse)
        {
            LootLockerListCatalogItemsWithArraysResponse parsedResponse =
                Deserialize<LootLockerListCatalogItemsWithArraysResponse>(serverResponse);
            success = parsedResponse.success;
            statusCode = parsedResponse.statusCode;
            text = parsedResponse.text;
            errorData = parsedResponse.errorData;
            if (!success)
            {
                return;
            }

            catalog = parsedResponse.catalog;
            entries = parsedResponse.entries;
            pagination = parsedResponse.pagination;

            if (parsedResponse.assets_details != null && parsedResponse.assets_details.Length > 0)
            {
                asset_details = new Dictionary<LootLockerItemDetailsKey, LootLockerAssetDetails>();
                optional_asset_detail_variants = new Dictionary<LootLockerAssetItemDetailsKey, LootLockerAssetDetails>();
                foreach (var detail in parsedResponse.assets_details)
                {
                    if (detail == null)
                        continue;
                    if (!string.IsNullOrEmpty(detail.variation_id) || !string.IsNullOrEmpty(detail.rental_option_id))
                    {
                        // Populate for backward compatibility
                        optional_asset_detail_variants[detail.GetAssetItemDetailsKey()] = detail;
                    }
                    else
                    {
                        asset_details[detail.GetItemDetailsKey()] = detail;
                    }
                }
            }

            if (parsedResponse.progression_points_details != null &&
                parsedResponse.progression_points_details.Length > 0)
            {
                progression_points_details = new Dictionary<LootLockerItemDetailsKey, LootLockerProgressionPointDetails>();
                foreach (var detail in parsedResponse.progression_points_details)
                {
                    progression_points_details[detail.GetItemDetailsKey()] = detail;
                }
            }

            if (parsedResponse.progression_resets_details != null &&
                parsedResponse.progression_resets_details.Length > 0)
            {
                progression_resets_details = new Dictionary<LootLockerItemDetailsKey, LootLockerProgressionResetDetails>();
                foreach (var detail in parsedResponse.progression_resets_details)
                {
                    progression_resets_details[detail.GetItemDetailsKey()] = detail;
                }
            }

            if (parsedResponse.currency_details != null && parsedResponse.currency_details.Length > 0)
            {
                currency_details = new Dictionary<LootLockerItemDetailsKey, LootLockerCurrencyDetails>();
                foreach (var detail in parsedResponse.currency_details)
                {
                    currency_details[detail.GetItemDetailsKey()] = detail;
                }
            }

            if (parsedResponse.group_details != null && parsedResponse.group_details.Length > 0)
            {
                group_details = new Dictionary<LootLockerItemDetailsKey, LootLockerGroupDetails>();
                foreach (var detail in parsedResponse.group_details)
                {
                    group_details[detail.GetItemDetailsKey()] = detail;
                }
            }

            if (parsedResponse.item_template_details != null && parsedResponse.item_template_details.Length > 0)
            {
                item_template_details = new Dictionary<LootLockerItemDetailsKey, LootLockerItemTemplateDetails>();
                foreach (var detail in parsedResponse.item_template_details)
                {
                    item_template_details[detail.GetItemDetailsKey()] = detail;
                }
            }
        }

        /// <summary>
        /// A catalog entry with all relevant entity details inlined for convenient access without separate lookup maps.
        /// </summary>
        public class LootLockerInlinedCatalogEntry : LootLockerCatalogEntry
        {

            /// <summary>
            /// Asset details inlined for this catalog entry, will be null if the entity_kind is not asset
            /// </summary>
            public LootLockerAssetDetails asset_details { get; set; }

            /// <summary>
            /// This is a list of potentially matching asset details for this catalog entry, in case there are multiple variations / rental options
            /// Asset Variations and Rental Options are deprecated features, this is added for backward compatibility only
            /// </summary>
            public List<LootLockerAssetDetails> optional_asset_detail_variants { get; set; }

            /// <summary>
            /// Progression point details inlined for this catalog entry, will be null if the entity_kind is not progression_points
            /// </summary>
            public LootLockerProgressionPointDetails progression_point_details { get; set; }

            /// <summary>
            /// Progression reset details inlined for this catalog entry, will be null if the entity_kind is not progression_reset
            /// </summary>
            public LootLockerProgressionResetDetails progression_reset_details { get; set; }

            /// <summary>
            /// Currency details inlined for this catalog entry, will be null if the entity_kind is not currency
            /// </summary>
            public LootLockerCurrencyDetails currency_details { get; set; }

            /// <summary>
            /// Group details inlined for this catalog entry, will be null if the entity_kind is not group
            /// </summary>
            public LootLockerInlinedGroupDetails group_details { get; set; }

            /// <summary>
            /// Item template details inlined for this catalog entry, will be null if the entity_kind is not item_template
            /// </summary>
            public LootLockerItemTemplateDetails item_template_details { get; set; }

            public LootLockerInlinedCatalogEntry(LootLockerCatalogEntry entry, LootLockerListCatalogPricesV2Response catalogListing)
            {
                created_at = entry.created_at;
                entity_kind = entry.entity_kind;
                entity_name = entry.entity_name;
                entity_id = entry.entity_id;
                listings = entry.listings;
                prices = entry.prices;
                catalog_listing_id = entry.catalog_listing_id;
                purchasable = entry.purchasable;

                switch (entity_kind)
                {
                    case LootLockerCatalogEntryEntityKind.asset:
                        if (catalogListing.asset_details.ContainsKey(entry.GetItemDetailsKey()))
                        {
                            asset_details = catalogListing.asset_details[entry.GetItemDetailsKey()];
                        }
                        else
                        {
                            optional_asset_detail_variants = new List<LootLockerAssetDetails>();
                            foreach (var optionalAssetDetailVariant in catalogListing.optional_asset_detail_variants)
                            {
                                if (entry.GetItemDetailsKey() == optionalAssetDetailVariant.Value.GetItemDetailsKey())
                                {
                                    optional_asset_detail_variants.Add(optionalAssetDetailVariant.Value);
                                }
                            }
                        }
                        break;
                    case LootLockerCatalogEntryEntityKind.currency:
                        if (catalogListing.currency_details.ContainsKey(entry.GetItemDetailsKey()))
                        {
                            currency_details = catalogListing.currency_details[entry.GetItemDetailsKey()];
                        }
                        break;
                    case LootLockerCatalogEntryEntityKind.progression_points:
                        if (catalogListing.progression_points_details.ContainsKey(entry.GetItemDetailsKey()))
                        {
                            progression_point_details = catalogListing.progression_points_details[entry.GetItemDetailsKey()];
                        }
                        break;
                    case LootLockerCatalogEntryEntityKind.progression_reset:
                        if (catalogListing.progression_resets_details.ContainsKey(entry.GetItemDetailsKey()))
                        {
                            progression_reset_details = catalogListing.progression_resets_details[entry.GetItemDetailsKey()];
                        }
                        break;
                    case LootLockerCatalogEntryEntityKind.item_template:
                        if (catalogListing.item_template_details != null && catalogListing.item_template_details.ContainsKey(entry.GetItemDetailsKey()))
                        {
                            item_template_details = catalogListing.item_template_details[entry.GetItemDetailsKey()];
                        }
                        break;
                    case LootLockerCatalogEntryEntityKind.group:
                        if (!catalogListing.group_details.ContainsKey(entry.GetItemDetailsKey()))
                            break;

                        var catalogLevelGroup = catalogListing.group_details[entry.GetItemDetailsKey()];

                        LootLockerInlinedGroupDetails inlinedGroupDetails = new LootLockerInlinedGroupDetails();

                        inlinedGroupDetails.name = catalogLevelGroup.name;
                        inlinedGroupDetails.description = catalogLevelGroup.description;
                        inlinedGroupDetails.id = catalogLevelGroup.id;
                        inlinedGroupDetails.associations = catalogLevelGroup.associations;

                        Dictionary<LootLockerAssetItemDetailsKey, bool> processedOptionalAssetDetails = new Dictionary<LootLockerAssetItemDetailsKey, bool>();
                        foreach (var association in catalogLevelGroup.associations)
                        {
                            switch (association.kind)
                            {
                                case LootLockerCatalogEntryEntityKind.asset:
                                    if (catalogListing.asset_details.ContainsKey(association.GetItemDetailsKey()))
                                    {
                                        inlinedGroupDetails.assetDetails.Add(catalogListing.asset_details[association.GetItemDetailsKey()]);
                                    }
                                    else
                                    {
                                        foreach (var optionalAssetDetailVariant in catalogListing.optional_asset_detail_variants)
                                        {
                                            if(processedOptionalAssetDetails.ContainsKey(optionalAssetDetailVariant.Key))
                                                continue;
                                            if (association.GetItemDetailsKey() == optionalAssetDetailVariant.Value.GetItemDetailsKey())
                                            {
                                                inlinedGroupDetails.assetDetails.Add(optionalAssetDetailVariant.Value);
                                                processedOptionalAssetDetails[optionalAssetDetailVariant.Key] = true;
                                            }
                                        }
                                    }
                                    break;
                                case LootLockerCatalogEntryEntityKind.item_template:
                                    if (catalogListing.item_template_details != null && catalogListing.item_template_details.ContainsKey(association.GetItemDetailsKey()))
                                    {
                                        inlinedGroupDetails.itemTemplateDetails.Add(catalogListing.item_template_details[association.GetItemDetailsKey()]);
                                    }
                                    break;
                                case LootLockerCatalogEntryEntityKind.progression_points:
                                    if (catalogListing.progression_points_details.ContainsKey(association.GetItemDetailsKey()))
                                    {
                                        inlinedGroupDetails.progressionPointDetails.Add(catalogListing.progression_points_details[association.GetItemDetailsKey()]);
                                    }
                                    break;
                                case LootLockerCatalogEntryEntityKind.progression_reset:
                                    if (catalogListing.progression_resets_details.ContainsKey(association.GetItemDetailsKey()))
                                    {
                                        inlinedGroupDetails.progressionResetDetails.Add(catalogListing.progression_resets_details[association.GetItemDetailsKey()]);
                                    }
                                    break;
                                case LootLockerCatalogEntryEntityKind.currency:
                                    if (catalogListing.currency_details.ContainsKey(association.GetItemDetailsKey()))
                                    {
                                        inlinedGroupDetails.currencyDetails.Add(catalogListing.currency_details[association.GetItemDetailsKey()]);
                                    }
                                    break;
                                case LootLockerCatalogEntryEntityKind.group:
                                default:
                                    break;
                            }
                        }

                        group_details = inlinedGroupDetails;

                        break;
                    default:
                        break;
                }

            }
        }

        /// <summary>
        /// Get all the entries with details inlined into the entries themselves
        /// </summary>
        public LootLockerInlinedCatalogEntry[] GetLootLockerInlinedCatalogEntries()
        {
            List<LootLockerInlinedCatalogEntry> inlinedEntries = new List<LootLockerInlinedCatalogEntry>();
            foreach (var lootLockerCatalogEntry in entries)
            {
                inlinedEntries.Add(new LootLockerInlinedCatalogEntry(
                    lootLockerCatalogEntry,
                    this
                    ));
            }
            return inlinedEntries.ToArray();
        }
    }
}
