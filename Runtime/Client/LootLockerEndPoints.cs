using System;
using UnityEngine;

namespace LootLocker
{
    public class LootLockerEndPoints 
    {
        // Authentication
        [Header("Authentication")]
        public static EndPointClass playerVerification = new EndPointClass("v1/player/verify", LootLockerHTTPMethod.POST);
        public static EndPointClass authenticationRequest = new EndPointClass("v2/session", LootLockerHTTPMethod.POST);
        public static EndPointClass guestSessionRequest = new EndPointClass("v2/session/guest", LootLockerHTTPMethod.POST);
        public static EndPointClass endingSession = new EndPointClass("v1/session", LootLockerHTTPMethod.DELETE);
        public static EndPointClass nintendoSwitchSessionRequest = new EndPointClass("session/nintendo-switch", LootLockerHTTPMethod.POST);
        public static EndPointClass epicSessionRequest = new EndPointClass("session/epic", LootLockerHTTPMethod.POST);
        public static EndPointClass discordSessionRequest = new EndPointClass("session/discord", LootLockerHTTPMethod.POST);
        public static EndPointClass discordRefreshSessionRequest = new EndPointClass("session/discord", LootLockerHTTPMethod.POST);
        public static EndPointClass metaSessionRequest = new EndPointClass("session/meta", LootLockerHTTPMethod.POST);
        public static EndPointClass xboxSessionRequest = new EndPointClass("session/xbox-one", LootLockerHTTPMethod.POST);
        public static EndPointClass appleSessionRequest = new EndPointClass("session/apple", LootLockerHTTPMethod.POST);
        public static EndPointClass appleGameCenterSessionRequest = new EndPointClass("session/apple/game-center", LootLockerHTTPMethod.POST);
        public static EndPointClass googleSessionRequest = new EndPointClass("session/google", LootLockerHTTPMethod.POST);
        public static EndPointClass googlePlayGamesSessionRequest = new EndPointClass("session/google-play-games/v1/login", LootLockerHTTPMethod.POST);
        public static EndPointClass googlePlayGamesRefreshSessionRequest = new EndPointClass("session/google-play-games/v1/login", LootLockerHTTPMethod.POST);
        public static EndPointClass steamSessionRequest = new EndPointClass("session/steam", LootLockerHTTPMethod.POST);
        public static EndPointClass playstationNetworkv3SessionRequest = new EndPointClass("session/psn-v3/v1/login", LootLockerHTTPMethod.POST);
        public static EndPointClass banStatusRequest = new EndPointClass("session/ban-status", LootLockerHTTPMethod.POST);

        // Connected Accounts
        [Header("Connected Accounts")]
        public static EndPointClass listConnectedAccounts = new EndPointClass("v1/connected-accounts", LootLockerHTTPMethod.GET);
        public static EndPointClass disconnectAccount = new EndPointClass("player/providers/{0}", LootLockerHTTPMethod.DELETE);
        public static EndPointClass connectProviderToAccount = new EndPointClass("v1/connected-accounts/{0}", LootLockerHTTPMethod.PUT);
        public static EndPointClass attachRemoteSessionToAccount = new EndPointClass("v1/connected-accounts/attach", LootLockerHTTPMethod.PUT);
        public static EndPointClass transferProvidersBetweenAccountsEndpoint = new EndPointClass("v1/connected-accounts/transfer-providers", LootLockerHTTPMethod.PUT);

                // Identity
                // The identity surface is served from the domain root, not from /game, so these use the Base role.
                [Header("Identity")]
                public static EndPointClass getIdentity = new EndPointClass("identity/v1", LootLockerHTTPMethod.GET, LootLockerEnums.LootLockerCallerRole.Base);
                public static EndPointClass lookupIdentities = new EndPointClass("identity/v1/lookup", LootLockerHTTPMethod.POST, LootLockerEnums.LootLockerCallerRole.Base);
                public static EndPointClass linkIdentityProvider = new EndPointClass("identity/v1/link", LootLockerHTTPMethod.POST, LootLockerEnums.LootLockerCallerRole.Base);
                public static EndPointClass unlinkIdentityProvider = new EndPointClass("identity/v1/link/{0}", LootLockerHTTPMethod.DELETE, LootLockerEnums.LootLockerCallerRole.Base);
                public static EndPointClass previewIdentityMerge = new EndPointClass("identity/v1/merge/preview", LootLockerHTTPMethod.POST, LootLockerEnums.LootLockerCallerRole.Base);
                public static EndPointClass mergeIdentities = new EndPointClass("identity/v1/merge", LootLockerHTTPMethod.POST, LootLockerEnums.LootLockerCallerRole.Base);

        // Publisher Account
        // The publisher-account surface is served from the domain root, not from /game, so these use the Base role.
        [Header("Publisher Account")]
        public static EndPointClass publisherAccountSignUp = new EndPointClass("publisher-account/v1/signup", LootLockerHTTPMethod.POST, LootLockerEnums.LootLockerCallerRole.Base);
        public static EndPointClass publisherAccountLogin = new EndPointClass("publisher-account/v1/login", LootLockerHTTPMethod.POST, LootLockerEnums.LootLockerCallerRole.Base);
        public static EndPointClass publisherAccountRequestVerification = new EndPointClass("publisher-account/v1/verify/request", LootLockerHTTPMethod.POST, LootLockerEnums.LootLockerCallerRole.Base);
        public static EndPointClass publisherAccountConfirmVerification = new EndPointClass("publisher-account/v1/verify/confirm", LootLockerHTTPMethod.POST, LootLockerEnums.LootLockerCallerRole.Base);
        public static EndPointClass publisherAccountRequestPasswordReset = new EndPointClass("publisher-account/v1/password/reset/request", LootLockerHTTPMethod.POST, LootLockerEnums.LootLockerCallerRole.Base);
        public static EndPointClass publisherAccountConfirmPasswordReset = new EndPointClass("publisher-account/v1/password/reset/confirm", LootLockerHTTPMethod.POST, LootLockerEnums.LootLockerCallerRole.Base);
        public static EndPointClass publisherAccountRequestMagicLink = new EndPointClass("publisher-account/v1/magic-link/request", LootLockerHTTPMethod.POST, LootLockerEnums.LootLockerCallerRole.Base);
        public static EndPointClass publisherAccountConfirmMagicLink = new EndPointClass("publisher-account/v1/magic-link/confirm", LootLockerHTTPMethod.POST, LootLockerEnums.LootLockerCallerRole.Base);
        public static EndPointClass publisherAccountExchangeSession = new EndPointClass("publisher-account/v1/session/exchange", LootLockerHTTPMethod.POST, LootLockerEnums.LootLockerCallerRole.Base);
        public static EndPointClass publisherAccountRevokeSession = new EndPointClass("publisher-account/v1/session/revoke", LootLockerHTTPMethod.POST, LootLockerEnums.LootLockerCallerRole.Base);
        public static EndPointClass publisherAccountListSessions = new EndPointClass("publisher-account/v1/session/list", LootLockerHTTPMethod.POST, LootLockerEnums.LootLockerCallerRole.Base);
        public static EndPointClass publisherAccountDeleteAccount = new EndPointClass("publisher-account/v1/account/delete", LootLockerHTTPMethod.POST, LootLockerEnums.LootLockerCallerRole.Base);
        public static EndPointClass publisherAccountCompleteLease = new EndPointClass("publisher-account/v1/session/lease", LootLockerHTTPMethod.POST, LootLockerEnums.LootLockerCallerRole.Base);

        // Remote Sessions
        [Header("Remote Sessions")]
        public static EndPointClass leaseRemoteSession = new EndPointClass("session/remote/lease", LootLockerHTTPMethod.POST);
        public static EndPointClass leaseRemoteSessionForLinking = new EndPointClass("session/remote/link/lease", LootLockerHTTPMethod.POST);
        public static EndPointClass startRemoteSession = new EndPointClass("session/remote", LootLockerHTTPMethod.POST);

        // White Label Login
        [Header("White Label Login")]
        public static EndPointClass whiteLabelSignUp = new EndPointClass("white-label-login/sign-up", LootLockerHTTPMethod.POST, LootLockerEnums.LootLockerCallerRole.Base);
        public static EndPointClass whiteLabelSignUpFields = new EndPointClass("white-label-login/sign-up/fields", LootLockerHTTPMethod.GET, LootLockerEnums.LootLockerCallerRole.Base);
        public static EndPointClass whiteLabelLogin = new EndPointClass("white-label-login/login", LootLockerHTTPMethod.POST, LootLockerEnums.LootLockerCallerRole.Base);
        public static EndPointClass whiteLabelVerifySession = new EndPointClass("white-label-login/verify-session", LootLockerHTTPMethod.POST, LootLockerEnums.LootLockerCallerRole.Base);
        public static EndPointClass whiteLabelRequestPasswordReset = new EndPointClass("white-label-login/request-reset-password", LootLockerHTTPMethod.POST, LootLockerEnums.LootLockerCallerRole.Base);
        public static EndPointClass whiteLabelRequestAccountVerification = new EndPointClass("white-label-login/request-verification", LootLockerHTTPMethod.POST, LootLockerEnums.LootLockerCallerRole.Base);
        public static EndPointClass whiteLabelLoginSessionRequest = new EndPointClass("v2/session/white-label", LootLockerHTTPMethod.POST, LootLockerEnums.LootLockerCallerRole.Base);

        // Player
        [Header("Player")]
        public static EndPointClass getInfoFromSession = new EndPointClass("player/hazy-hammock/v1/info", LootLockerHTTPMethod.GET);
        public static EndPointClass listPlayerInfo = new EndPointClass("player/hazy-hammock/v1/info", LootLockerHTTPMethod.POST);
        public static EndPointClass getInventory = new EndPointClass("v1/player/inventory/list", LootLockerHTTPMethod.GET);
        public static EndPointClass listSimplifiedInventory = new EndPointClass("player/inventories/v1", LootLockerHTTPMethod.POST);
        public static EndPointClass getCurrencyBalance = new EndPointClass("v1/player/balance", LootLockerHTTPMethod.GET);
        public static EndPointClass playerAssetNotifications = new EndPointClass("v1/player/notification/assets", LootLockerHTTPMethod.GET);
        public static EndPointClass playerAssetDeactivationNotification = new EndPointClass("v1/player/notification/deactivations", LootLockerHTTPMethod.GET);
        public static EndPointClass initiateDlcMigration = new EndPointClass("v1/player/dlcs", LootLockerHTTPMethod.POST);
        public static EndPointClass getDlcMigration = new EndPointClass("v1/player/dlcs", LootLockerHTTPMethod.GET);
        public static EndPointClass setProfilePrivate = new EndPointClass("v1/player/profile/public", LootLockerHTTPMethod.DELETE);
        public static EndPointClass setProfilePublic = new EndPointClass("v1/player/profile/public", LootLockerHTTPMethod.POST);
        public static EndPointClass getPlayerName = new EndPointClass("player/name", LootLockerHTTPMethod.GET);
        public static EndPointClass setPlayerName = new EndPointClass("player/name", LootLockerHTTPMethod.PATCH);
        public static EndPointClass deletePlayer = new EndPointClass("player", LootLockerHTTPMethod.DELETE);
        public static EndPointClass lookupPlayerNames = new EndPointClass("player/lookup/name", LootLockerHTTPMethod.GET);
        public static EndPointClass lookupPlayer1stPartyPlatformIDs = new EndPointClass("player/lookup/ids", LootLockerHTTPMethod.GET);
        public static EndPointClass getPlayerFiles = new EndPointClass("player/files", LootLockerHTTPMethod.GET);
        public static EndPointClass getPlayerFilesByPlayerId = new EndPointClass("player/{0}/files", LootLockerHTTPMethod.GET);
        public static EndPointClass getSingleplayerFile = new EndPointClass("player/files/{0}", LootLockerHTTPMethod.GET);
        public static EndPointClass uploadPlayerFile = new EndPointClass("player/files", LootLockerHTTPMethod.UPLOAD_FILE);
        public static EndPointClass updatePlayerFile = new EndPointClass("/player/files/{0}", LootLockerHTTPMethod.UPDATE_FILE);
        public static EndPointClass deletePlayerFile = new EndPointClass("/player/files/{0}", LootLockerHTTPMethod.DELETE);
        public static EndPointClass listPlayerFileRevisions = new EndPointClass("player/files/{0}/revisions", LootLockerHTTPMethod.GET);
        public static EndPointClass getPlayerFileRevision = new EndPointClass("player/files/{0}/revisions/{1}", LootLockerHTTPMethod.GET);
        public static EndPointClass promotePlayerFileRevision = new EndPointClass("player/files/{0}/revisions/{1}/current", LootLockerHTTPMethod.POST);
        public static EndPointClass getPlayerFileByKey = new EndPointClass("player/files/key/{0}", LootLockerHTTPMethod.GET);
        public static EndPointClass listPlayerFileRevisionsByKey = new EndPointClass("player/files/key/{0}/revisions", LootLockerHTTPMethod.GET);
        public static EndPointClass getPlayerFileRevisionByKey = new EndPointClass("player/files/key/{0}/revisions/{1}", LootLockerHTTPMethod.GET);
        public static EndPointClass promotePlayerFileRevisionByKey = new EndPointClass("player/files/key/{0}/revisions/{1}/current", LootLockerHTTPMethod.POST);
        public static EndPointClass deletePlayerFileByKey = new EndPointClass("player/files/key/{0}", LootLockerHTTPMethod.DELETE);
        public static EndPointClass createPlayerFileDownloadLink = new EndPointClass("player/files/{0}/download-link/v1", LootLockerHTTPMethod.POST);

        // Player Progressions
        [Header("Player Progressions")]
        public static EndPointClass getAllPlayerProgressions = new EndPointClass("player/progressions", LootLockerHTTPMethod.GET);
        public static EndPointClass getAllOtherPlayersProgressions = new EndPointClass("player/progressions/player/{0}", LootLockerHTTPMethod.GET);
        public static EndPointClass getSinglePlayerProgression = new EndPointClass("player/progressions/{0}", LootLockerHTTPMethod.GET);
        public static EndPointClass getSingleOtherPlayersProgression = new EndPointClass("player/progressions/{0}/player/{1}", LootLockerHTTPMethod.GET);
        public static EndPointClass addPointsToPlayerProgression = new EndPointClass("player/progressions/{0}/points/add", LootLockerHTTPMethod.POST);
        public static EndPointClass subtractPointsFromPlayerProgression = new EndPointClass("player/progressions/{0}/points/subtract", LootLockerHTTPMethod.POST);
        public static EndPointClass resetPlayerProgression = new EndPointClass("player/progressions/{0}/reset", LootLockerHTTPMethod.POST);
        public static EndPointClass deletePlayerProgression = new EndPointClass("player/progressions/{0}", LootLockerHTTPMethod.DELETE);

        // Class
        [Header("Class")]
        public static EndPointClass classLoadouts = new EndPointClass("v1/player/character/loadout", LootLockerHTTPMethod.GET);
        public static EndPointClass getOtherPlayersClassLoadouts = new EndPointClass("v1/player/character/loadout/{0}?platform={1}", LootLockerHTTPMethod.GET);
        public static EndPointClass getOtherPlayersClassLoadoutsByUid = new EndPointClass("v1/player/character/loadout/puid/{0}", LootLockerHTTPMethod.GET);
        public static EndPointClass updateClass = new EndPointClass("v1/player/character/{0}", LootLockerHTTPMethod.PUT);
        public static EndPointClass equipIDAssetToDefaultClass = new EndPointClass("v1/player/equip", LootLockerHTTPMethod.POST);
        public static EndPointClass equipGlobalAssetToDefaultClass = new EndPointClass("v1/player/equip", LootLockerHTTPMethod.POST);
        public static EndPointClass equipIDAssetToClass = new EndPointClass("v1/player/character/{0}/equip", LootLockerHTTPMethod.POST);
        public static EndPointClass equipGlobalAssetToClass = new EndPointClass("v1/player/character/{0}/equip", LootLockerHTTPMethod.POST);
        public static EndPointClass unEquipIDAssetToDefaultClass = new EndPointClass("v1/player/equip/{0}", LootLockerHTTPMethod.DELETE);
        public static EndPointClass unEquipIDAssetToClass = new EndPointClass("v1/player/character/{0}/equip/{1}", LootLockerHTTPMethod.DELETE);
        public static EndPointClass getCurrentLoadoutToDefaultClass = new EndPointClass("v1/player/loadout", LootLockerHTTPMethod.GET);
        public static EndPointClass getOtherPlayersLoadoutToDefaultClass = new EndPointClass("v1/player/loadout/{0}?platform={1}", LootLockerHTTPMethod.GET);
        public static EndPointClass getEquipableContextToDefaultClass = new EndPointClass("v1/player/character/contexts", LootLockerHTTPMethod.GET);
        public static EndPointClass getEquipableContextbyClass = new EndPointClass("v1/player/character/{0}/contexts", LootLockerHTTPMethod.GET);
        public static EndPointClass createClass = new EndPointClass("v1/player/character", LootLockerHTTPMethod.POST);
        public static EndPointClass deleteClass = new EndPointClass("v1/player/character/{0}", LootLockerHTTPMethod.DELETE);
        public static EndPointClass listClassTypes = new EndPointClass("v1/player/character/types", LootLockerHTTPMethod.GET);
        public static EndPointClass listPlayerClasses = new EndPointClass("v1/player/character/list", LootLockerHTTPMethod.GET);

        // Hero
        [Header("Hero")]
        public static EndPointClass getGameHeroes = new EndPointClass("v1/heroes", LootLockerHTTPMethod.GET);
        public static EndPointClass getHero = new EndPointClass("v1/player/heroes/{0}", LootLockerHTTPMethod.GET);
        public static EndPointClass listPlayerHeroes = new EndPointClass("v1/player/heroes", LootLockerHTTPMethod.GET);
        public static EndPointClass listOtherPlayersHeroesBySteamID64 = new EndPointClass("v1/heroes/list/{0}", LootLockerHTTPMethod.GET);
        public static EndPointClass getOtherPlayersDefaultHeroBySteamID64 = new EndPointClass("v1/player/heroes/default/{0}", LootLockerHTTPMethod.GET);
        public static EndPointClass createHero = new EndPointClass("v1/player/heroes/", LootLockerHTTPMethod.POST);
        public static EndPointClass updateHero = new EndPointClass("v1/player/heroes/{0}", LootLockerHTTPMethod.PUT);
        public static EndPointClass deleteHero = new EndPointClass("v1/player/heroes/{0}", LootLockerHTTPMethod.DELETE);
        public static EndPointClass getHeroInventory = new EndPointClass("v1/player/heroes/{0}/inventory", LootLockerHTTPMethod.GET);
        public static EndPointClass getHeroLoadout = new EndPointClass("v1/player/heroes/{0}/loadout", LootLockerHTTPMethod.GET);
        public static EndPointClass getOtherPlayersHeroLoadout = new EndPointClass("v1/heroes/{0}/loadout", LootLockerHTTPMethod.GET);
        public static EndPointClass addAssetToHeroLoadout = new EndPointClass("v1/player/heroes/{0}/loadout", LootLockerHTTPMethod.POST);
        public static EndPointClass addAssetVariationToHeroLoadout = new EndPointClass("v1/player/heroes/{0}/loadout", LootLockerHTTPMethod.POST);
        public static EndPointClass removeAssetFromHeroLoadout = new EndPointClass("v1/player/heroes/{0}/loadout/{1}", LootLockerHTTPMethod.DELETE);

        // Character Progressions
        [Header("Character Progressions")]
        public static EndPointClass getAllCharacterProgressions = new EndPointClass("player/characters/{0}/progressions", LootLockerHTTPMethod.GET);
        public static EndPointClass getSingleCharacterProgression = new EndPointClass("player/characters/{0}/progressions/{1}", LootLockerHTTPMethod.GET);
        public static EndPointClass addPointsToCharacterProgression = new EndPointClass("player/characters/{0}/progressions/{1}/points/add", LootLockerHTTPMethod.POST);
        public static EndPointClass subtractPointsFromCharacterProgression = new EndPointClass("player/characters/{0}/progressions/{1}/points/subtract", LootLockerHTTPMethod.POST);
        public static EndPointClass resetCharacterProgression = new EndPointClass("player/characters/{0}/progressions/{1}/reset", LootLockerHTTPMethod.POST);
        public static EndPointClass deleteCharacterProgression = new EndPointClass("player/characters/{0}/progressions/{1}", LootLockerHTTPMethod.DELETE);

        // Persistent player storage 
        [Header("Persistent Player Storage")]
        public static EndPointClass getEntirePersistentStorage = new EndPointClass("v1/player/storage", LootLockerHTTPMethod.GET);
        public static EndPointClass getSingleKeyFromPersistentStorage = new EndPointClass("v1/player/storage?key={0}", LootLockerHTTPMethod.GET);
        public static EndPointClass updateOrCreateKeyValue = new EndPointClass("v1/player/storage", LootLockerHTTPMethod.POST);
        public static EndPointClass deleteKeyValue = new EndPointClass("v1/player/storage?key={0}", LootLockerHTTPMethod.DELETE);
        public static EndPointClass getOtherPlayersPublicKeyValuePairs = new EndPointClass("v1/player/{0}/storage", LootLockerHTTPMethod.GET);

        // Assets 
        [Header("Assets")]
        public static EndPointClass gettingContexts = new EndPointClass("v1/contexts", LootLockerHTTPMethod.GET);
        public static EndPointClass gettingAssetListWithCount = new EndPointClass("v1/assets/list?count={0}", LootLockerHTTPMethod.GET);
        public static EndPointClass getAssetsById = new EndPointClass("v1/assets/by/id?asset_ids={0}", LootLockerHTTPMethod.GET);

        public static EndPointClass ListAssets = new EndPointClass("assets/artful-alpaca/v1", LootLockerHTTPMethod.POST);
        public static EndPointClass gettingAssetInformationForOneorMoreAssets = new EndPointClass("v1/asset/{0}", LootLockerHTTPMethod.GET);
        public static EndPointClass listingFavouriteAssets = new EndPointClass("v1/asset/favourites", LootLockerHTTPMethod.GET);
        public static EndPointClass addingFavouriteAssets = new EndPointClass("v1/asset/{0}/favourite", LootLockerHTTPMethod.POST);
        public static EndPointClass removingFavouriteAssets = new EndPointClass("v1/asset/{0}/favourite", LootLockerHTTPMethod.DELETE);
        public static EndPointClass grantAssetToPlayerInventory = new EndPointClass("player/inventory/grant", LootLockerHTTPMethod.POST);
        
        // Asset storage 
        [Header("Asset Instances")]
        public static EndPointClass getAllKeyValuePairs = new EndPointClass("v1/asset/instance/storage", LootLockerHTTPMethod.GET);
        public static EndPointClass getAllKeyValuePairsToAnInstance = new EndPointClass("v1/asset/instance/{0}/storage", LootLockerHTTPMethod.GET);
        public static EndPointClass getAKeyValuePairById = new EndPointClass("v1/asset/instance/{0}/storage/{1}", LootLockerHTTPMethod.GET);
        public static EndPointClass createKeyValuePair = new EndPointClass("v1/asset/instance/{0}/storage", LootLockerHTTPMethod.POST);
        public static EndPointClass updateOneOrMoreKeyValuePair = new EndPointClass("v1/asset/instance/{0}/storage", LootLockerHTTPMethod.PUT);
        public static EndPointClass updateKeyValuePairById = new EndPointClass("v1/asset/instance/{0}/storage/{1}", LootLockerHTTPMethod.PUT);
        public static EndPointClass deleteKeyValuePair = new EndPointClass("v1/asset/instance/{0}/storage/{1}", LootLockerHTTPMethod.DELETE);
        public static EndPointClass inspectALootBox = new EndPointClass("v1/asset/instance/{0}/inspect", LootLockerHTTPMethod.GET);
        public static EndPointClass openALootBox = new EndPointClass("v1/asset/instance/{0}/open", LootLockerHTTPMethod.PUT);
        public static EndPointClass deleteAssetInstanceFromPlayerInventory = new EndPointClass("player/inventory/{0}", LootLockerHTTPMethod.DELETE);

        // Asset instance progressions
        [Header("Asset instance progressions")]
        public static EndPointClass getAllAssetInstanceProgressions = new EndPointClass("player/assets/instances/{0}/progressions", LootLockerHTTPMethod.GET);
        public static EndPointClass getSingleAssetInstanceProgression = new EndPointClass("player/assets/instances/{0}/progressions/{1}", LootLockerHTTPMethod.GET);
        public static EndPointClass addPointsToAssetInstanceProgression = new EndPointClass("player/assets/instances/{0}/progressions/{1}/points/add", LootLockerHTTPMethod.POST);
        public static EndPointClass subtractPointsFromAssetInstanceProgression = new EndPointClass("player/assets/instances/{0}/progressions/{1}/points/subtract", LootLockerHTTPMethod.POST);
        public static EndPointClass resetAssetInstanceProgression = new EndPointClass("player/assets/instances/{0}/progressions/{1}/reset", LootLockerHTTPMethod.POST);
        public static EndPointClass deleteAssetInstanceProgression = new EndPointClass("player/assets/instances/{0}/progressions/{1}", LootLockerHTTPMethod.DELETE);
        
        // UGC
        [Header("UGC")]
        public static EndPointClass creatingAnAssetCandidate = new EndPointClass("v1/player/assets/candidates", LootLockerHTTPMethod.POST);
        public static EndPointClass updatingAnAssetCandidate = new EndPointClass("v1/player/assets/candidates/{0}", LootLockerHTTPMethod.PUT);
        public static EndPointClass gettingASingleAssetCandidate = new EndPointClass("v1/player/assets/candidates/{0}", LootLockerHTTPMethod.GET);
        public static EndPointClass deletingAnAssetCandidate = new EndPointClass("v1/player/assets/candidates/{0}", LootLockerHTTPMethod.DELETE);
        public static EndPointClass listingAssetCandidates = new EndPointClass("v1/player/assets/candidates", LootLockerHTTPMethod.GET);
        public static EndPointClass addingFilesToAssetCandidates = new EndPointClass("v1/player/assets/candidates/{0}/file", LootLockerHTTPMethod.UPLOAD_FILE);
        public static EndPointClass removingFilesFromAssetCandidates = new EndPointClass("v1/player/assets/candidates/{0}/file/{1}", LootLockerHTTPMethod.DELETE);

        // Maps
        [Header("Maps")]
        public static EndPointClass gettingAllMaps = new EndPointClass("v1/maps", LootLockerHTTPMethod.GET);

        // Purchase
        [Header("Purchase")]
        public static EndPointClass pollingOrderStatus = new EndPointClass("v1/purchase/{0}", LootLockerHTTPMethod.GET);
        public static EndPointClass activatingARentalAsset = new EndPointClass("v1/asset/instance/{0}/activate", LootLockerHTTPMethod.POST);

        public static EndPointClass purchaseCatalogItem = new EndPointClass("purchase", LootLockerHTTPMethod.POST);
        public static EndPointClass redeemAppleAppStorePurchase = new EndPointClass("store/apple/redeem", LootLockerHTTPMethod.POST);
        public static EndPointClass redeemGooglePlayStorePurchase = new EndPointClass("store/google/redeem", LootLockerHTTPMethod.POST);
        public static EndPointClass redeemEpicStorePurchase = new EndPointClass("store/epic/redeem", LootLockerHTTPMethod.POST);
        public static EndPointClass redeemPlayStationStorePurchase = new EndPointClass("store/playstation/redeem", LootLockerHTTPMethod.POST);
        public static EndPointClass xboxServiceTicket = new EndPointClass("store/xbox/ticket", LootLockerHTTPMethod.POST);
        public static EndPointClass redeemXboxStorePurchase = new EndPointClass("store/xbox/redeem", LootLockerHTTPMethod.POST);

        public static EndPointClass beginSteamPurchaseRedemption = new EndPointClass("store/steam/redeem/begin", LootLockerHTTPMethod.POST);
        public static EndPointClass querySteamPurchaseRedemptionStatus = new EndPointClass("store/steam/redeem/query", LootLockerHTTPMethod.POST);
        public static EndPointClass finalizeSteamPurchaseRedemption = new EndPointClass("store/steam/redeem/finalise", LootLockerHTTPMethod.POST);

        public static EndPointClass createStripeCheckoutSession = new EndPointClass("store/stripe/checkout", LootLockerHTTPMethod.POST);

        public static EndPointClass initiateAsyncPurchase = new EndPointClass("purchase/inspired-ibex/v1", LootLockerHTTPMethod.POST);
        public static EndPointClass pollAsyncPurchaseStatus = new EndPointClass("purchase/inspired-ibex/v1/{0}", LootLockerHTTPMethod.GET);
        public static EndPointClass retryAsyncPurchase = new EndPointClass("purchase/inspired-ibex/v1/{0}/retry", LootLockerHTTPMethod.POST);

        public static EndPointClass refundByEntitlementIds = new EndPointClass("refund/v1", LootLockerHTTPMethod.POST);

        // Triggers
        public static EndPointClass InvokeTriggers = new EndPointClass("triggers/cozy-crusader/v1", LootLockerHTTPMethod.POST);

        // Messages
        [Header("Messages")]
        public static EndPointClass getMessages = new EndPointClass("v1/messages", LootLockerHTTPMethod.GET);

        // Leaderboards
        [Header("Leaderboards")]
        public static EndPointClass listLeaderboards = new EndPointClass("leaderboards/", LootLockerHTTPMethod.GET);
        public static EndPointClass getMemberRank = new EndPointClass("leaderboards/{0}/member/{1}", LootLockerHTTPMethod.GET);
        public static EndPointClass getByListOfMembers = new EndPointClass("leaderboards/{0}/members", LootLockerHTTPMethod.POST);
        public static EndPointClass getAllMemberRanks = new EndPointClass("leaderboards/member/{0}?count={1}", LootLockerHTTPMethod.GET);
        public static EndPointClass getScoreList = new EndPointClass("leaderboards/{0}/list?count={1}", LootLockerHTTPMethod.GET);
        public static EndPointClass submitScore = new EndPointClass("leaderboards/{0}/submit", LootLockerHTTPMethod.POST);
        public static EndPointClass incrementScore = new EndPointClass("leaderboards/{0}/increment", LootLockerHTTPMethod.POST);
        public static EndPointClass queryScore = new EndPointClass("leaderboards/{0}/query", LootLockerHTTPMethod.POST);
        public static EndPointClass getLeaderboardData = new EndPointClass("leaderboards/{0}/info", LootLockerHTTPMethod.GET);
        public static EndPointClass listLeaderboardArchive = new EndPointClass("leaderboards/{0}/archive/list", LootLockerHTTPMethod.GET);
        public static EndPointClass getLeaderboardArchive = new EndPointClass("leaderboards/archive/read?key={0}&", LootLockerHTTPMethod.GET);
        
        // Progressions
        [Header("Progressions")]
        public static EndPointClass getAllProgressions = new EndPointClass("progressions", LootLockerHTTPMethod.GET);
        public static EndPointClass getSingleProgression = new EndPointClass("progressions/{0}", LootLockerHTTPMethod.GET);
        public static EndPointClass getProgressionTiers = new EndPointClass("progressions/{0}/tiers", LootLockerHTTPMethod.GET);
        public static EndPointClass getProgressionTier = new EndPointClass("progressions/{0}/tiers/{1}", LootLockerHTTPMethod.GET);

        // Drop Tables
        [Header("Drop Tables")]
        public static EndPointClass ComputeAndLockDropTable = new EndPointClass("v1/player/droptables/{0}/compute?asset_details={1}", LootLockerHTTPMethod.POST);
        public static EndPointClass PickDropsFromDropTable = new EndPointClass("v1/player/droptables/{0}/pick", LootLockerHTTPMethod.POST);

        // Currencies
        [Header("Currencies")]
        public static EndPointClass listCurrencies = new EndPointClass("currencies", LootLockerHTTPMethod.GET);
        public static EndPointClass getCurrencyDetails = new EndPointClass("currency/code/{0}", LootLockerHTTPMethod.GET);
        public static EndPointClass getCurrencyDenominationsByCode = new EndPointClass("currency/code/{0}/denominations", LootLockerHTTPMethod.GET);

        // Platform Keys
        [Header("Platform Keys")]
        public static EndPointClass listPlatformKeys = new EndPointClass("platform-keys/v1", LootLockerHTTPMethod.GET);

        // Balances
        [Header("Balances")]
        public static EndPointClass listBalancesInWallet = new EndPointClass("balances/wallet/{0}", LootLockerHTTPMethod.GET);
        public static EndPointClass getWalletByWalletId = new EndPointClass("wallet/{0}", LootLockerHTTPMethod.GET);
        public static EndPointClass getWalletByHolderId = new EndPointClass("wallet/holder/{0}", LootLockerHTTPMethod.GET);
        public static EndPointClass creditBalanceToWallet = new EndPointClass("balances/credit", LootLockerHTTPMethod.POST);
        public static EndPointClass debitBalanceToWallet = new EndPointClass("balances/debit", LootLockerHTTPMethod.POST);
        public static EndPointClass createWallet = new EndPointClass("wallet", LootLockerHTTPMethod.POST);

        // Catalogs
        [Header("Catalogs")]
        public static EndPointClass listCatalogs = new EndPointClass("catalogs", LootLockerHTTPMethod.GET);
        public static EndPointClass deprecatedListCatalogItemsByKey = new EndPointClass("catalog/key/{0}/prices", LootLockerHTTPMethod.GET);
        public static EndPointClass listCatalogItemsByKey = new EndPointClass("catalogs/inspired-ibex/v1/catalog/key/{0}/list", LootLockerHTTPMethod.GET);
        public static EndPointClass listCatalogItemsById = new EndPointClass("catalogs/inspired-ibex/v1/catalog/items", LootLockerHTTPMethod.POST);

        // Misc
        [Header("Misc")]
        public static EndPointClass ping = new EndPointClass("ping", LootLockerHTTPMethod.GET);
        public static EndPointClass gameInfo = new EndPointClass("info/v1", LootLockerHTTPMethod.POST);

        // Reports
        [Header("Reports")]
        public static EndPointClass reportsGetTypes = new EndPointClass("reports/types", LootLockerHTTPMethod.GET);
        public static EndPointClass reportsGetRemovedUGCForPlayer = new EndPointClass("player/ugc/removed", LootLockerHTTPMethod.GET);
        public static EndPointClass reportsCreatePlayer = new EndPointClass("reports/player", LootLockerHTTPMethod.POST);
        public static EndPointClass reportsCreateAsset = new EndPointClass("reports/asset", LootLockerHTTPMethod.POST);

        // Feedback
        [Header("Feedback")]
        public static EndPointClass listFeedbackCategories = new EndPointClass("feedback/category/entity/{0}", LootLockerHTTPMethod.GET);
        public static EndPointClass createFeedbackEntry = new EndPointClass("feedback", LootLockerHTTPMethod.POST);

        // Error Reports
        [Header("Error Reports")]
        public static EndPointClass createErrorReport = new EndPointClass("error-report", LootLockerHTTPMethod.POST);

        // Friends
        [Header("Friends")]
        public static EndPointClass listFriends = new EndPointClass("player/friends", LootLockerHTTPMethod.GET);
        public static EndPointClass getFriend = new EndPointClass("player/friends/{0}", LootLockerHTTPMethod.GET);
        public static EndPointClass listIncomingFriendReqeusts = new EndPointClass("player/friends/incoming", LootLockerHTTPMethod.GET);
        public static EndPointClass listOutgoingFriendRequests = new EndPointClass("player/friends/outgoing", LootLockerHTTPMethod.GET);
        public static EndPointClass sendFriendRequest = new EndPointClass("player/friends/{0}", LootLockerHTTPMethod.POST);
        public static EndPointClass acceptFriendRequest = new EndPointClass("player/friends/incoming/{0}/accept", LootLockerHTTPMethod.POST);
        public static EndPointClass declineFriendRequest = new EndPointClass("player/friends/incoming/{0}/decline", LootLockerHTTPMethod.POST);
        public static EndPointClass cancelOutgoingFriendRequest = new EndPointClass("player/friends/outgoing/{0}/cancel", LootLockerHTTPMethod.POST);
        public static EndPointClass listBlockedPlayers = new EndPointClass("player/friends/blocked", LootLockerHTTPMethod.GET);
        public static EndPointClass blockPlayer = new EndPointClass("player/friends/{0}/block", LootLockerHTTPMethod.POST);
        public static EndPointClass unblockPlayer = new EndPointClass("player/friends/{0}/unblock", LootLockerHTTPMethod.POST);
        public static EndPointClass deleteFriend = new EndPointClass("player/friends/{0}", LootLockerHTTPMethod.DELETE);

        // Followers
        [Header("Followers")]
        public static EndPointClass listFollowers = new EndPointClass("player/{0}/followers", LootLockerHTTPMethod.GET);
        public static EndPointClass listFollowing = new EndPointClass("player/{0}/following", LootLockerHTTPMethod.GET);
        public static EndPointClass followPlayer = new EndPointClass("player/{0}/followers/follow", LootLockerHTTPMethod.POST);
        public static EndPointClass unfollowPlayer = new EndPointClass("player/{0}/followers/unfollow", LootLockerHTTPMethod.DELETE);

        // Entitlements
        [Header("Entitlements")]
        public static EndPointClass listEntitlementHistory = new EndPointClass("entitlements", LootLockerHTTPMethod.GET);
        public static EndPointClass getSingleEntitlement = new EndPointClass("entitlements/{0}", LootLockerHTTPMethod.GET);

        // Metadata
        [Header("Metadata")]
        public static EndPointClass listMetadata = new EndPointClass("metadata/source/{0}/id/{1}", LootLockerHTTPMethod.GET);
        public static EndPointClass getMultisourceMetadata = new EndPointClass("metadata/multisource", LootLockerHTTPMethod.POST);
        public static EndPointClass metadataOperations = new EndPointClass("metadata", LootLockerHTTPMethod.POST);

        // Notifications
        [Header("Notifications")]
        public static EndPointClass ListNotifications = new EndPointClass("notifications/v1", LootLockerHTTPMethod.GET);
        public static EndPointClass ReadNotifications = new EndPointClass("notifications/v1/read", LootLockerHTTPMethod.PUT);
        public static EndPointClass ReadAllNotifications = new EndPointClass("notifications/v1/read/all", LootLockerHTTPMethod.PUT);

        // Broadcasts
        [Header("Broadcasts")]
        public static EndPointClass ListBroadcasts = new EndPointClass("broadcasts/v1", LootLockerHTTPMethod.GET);

        // Presence (WebSocket)
        [Header("Presence")]
        public static EndPointClass presenceWebSocket = new EndPointClass("presence/v1", LootLockerHTTPMethod.GET);

        // Referrals
        [Header("Referrals")]
        public static EndPointClass getReferralInvite = new EndPointClass("referrals/v1", LootLockerHTTPMethod.GET);
        public static EndPointClass listMyReferrals = new EndPointClass("referrals/v1/referrals", LootLockerHTTPMethod.GET);

        // Equipment
        [Header("Equipment")]
        public static EndPointClass getEquipmentLoadout = new EndPointClass("player/equipment/v1", LootLockerHTTPMethod.GET);
        public static EndPointClass getEntityEquipmentLoadout = new EndPointClass("player/equipment/v1/{0}/{1}", LootLockerHTTPMethod.GET);
        public static EndPointClass getOtherPlayersEquipmentLoadout = new EndPointClass("player/equipment/v1/players/{0}", LootLockerHTTPMethod.GET);
        public static EndPointClass listEquipmentSlotCandidates = new EndPointClass("player/equipment/v1/slots/{0}/candidates", LootLockerHTTPMethod.GET);
        public static EndPointClass equipToEquipmentSlot = new EndPointClass("player/equipment/v1/equip", LootLockerHTTPMethod.POST);
        public static EndPointClass unequipFromEquipmentSlot = new EndPointClass("player/equipment/v1/equip/{0}", LootLockerHTTPMethod.DELETE);

        // Playtests
        [Header("Playtests")]
        public static EndPointClass getPlaytestOnboardingStatus = new EndPointClass("playtests/{0}/status", LootLockerHTTPMethod.GET);
        public static EndPointClass completePlaytestOnboarding = new EndPointClass("playtests/{0}/complete", LootLockerHTTPMethod.POST);
        public static EndPointClass acknowledgePlaytestDocument = new EndPointClass("playtests/{0}/documents/{1}/acknowledge", LootLockerHTTPMethod.POST);

        // Surveys
        [Header("Surveys")]
        public static EndPointClass listSurveys = new EndPointClass("surveys/v1", LootLockerHTTPMethod.GET);
        public static EndPointClass getSurvey = new EndPointClass("surveys/v1/{0}", LootLockerHTTPMethod.GET);
        public static EndPointClass completeSurvey = new EndPointClass("surveys/v1/{0}/complete", LootLockerHTTPMethod.POST);

        // Items
        [Header("Items")]
        public static EndPointClass listItemTemplates = new EndPointClass("player/inventory/v1", LootLockerHTTPMethod.GET);
        public static EndPointClass listPlayerInventoryItems = new EndPointClass("player/inventory/v1/my", LootLockerHTTPMethod.GET);
        public static EndPointClass getPlayerInventoryItem = new EndPointClass("player/inventory/v1/{0}", LootLockerHTTPMethod.GET);
        public static EndPointClass deletePlayerInventoryItem = new EndPointClass("player/inventory/v1/{0}", LootLockerHTTPMethod.DELETE);
        public static EndPointClass consumePlayerInventoryItem = new EndPointClass("player/inventory/v1/{0}/consume", LootLockerHTTPMethod.POST);
        public static EndPointClass splitPlayerInventoryItemStack = new EndPointClass("player/inventory/v1/{0}/split", LootLockerHTTPMethod.POST);
        public static EndPointClass mergePlayerInventoryItemStacks = new EndPointClass("player/inventory/v1/merge", LootLockerHTTPMethod.POST);

        // DLCs
        [Header("DLCs")]
        public static EndPointClass checkDLCs = new EndPointClass("dlcs/v1/check", LootLockerHTTPMethod.POST);
    }

    [Serializable]
    public enum LootLockerHTTPMethod
    {
        GET = 0,
        POST = 1,
        DELETE = 2,
        PUT = 3,
        HEAD = 4,
        CREATE = 5,
        OPTIONS = 6,
        PATCH = 7,
        UPLOAD_FILE = 8,
        UPDATE_FILE = 9
    }
}
