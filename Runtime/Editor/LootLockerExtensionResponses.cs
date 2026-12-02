using System;
using System.Collections.Generic;

#if UNITY_EDITOR && UNITY_2021_3_OR_NEWER && !LOOTLOCKER_DISABLE_EDITOR_EXTENSION
using LootLocker.Extension.DataTypes;

namespace LootLocker.Extension.Requests
{
    public class MfaAdminLoginRequest
    {
        public string mfa_key { get; set; }
        public string secret { get; set; }
    }

    public class AdminLoginRequest
    {
        public string email { get; set; }
        public string password { get; set; }
    }

    public class KeyCreationRequest
    {
        public string name { get; set; }
        public string api_type { get; set; }
    }
}

namespace LootLocker.Extension.DataTypes
{
    public class Game
    {
        public int id { get; set; }
        public string title_id { get; set; }
        public string environment_id { get; set; }
        public System.DateTime created_at { get; set; }
        public bool is_demo { get; set; }
        public string trial_end_date { get; set; }
        public string name { get; set; }
        public string badge_url { get; set; }
        public string logo_url { get; set; }
        public DevelopmentGame development { get; set; }
        public string organisation_name { get; set; }

        /// <summary>
        /// Organisation this game belongs to. Populated during processing of the user information
        /// response so the x-org-id header can be sent for admin requests about this game.
        /// </summary>
        public int organisation_id { get; set; }
    }

    public class DevelopmentGame
    {
        public int id { get; set; }
        public string title_id { get; set; }
        public string environment_id { get; set; }
        public System.DateTime created_at { get; set; }
        public bool is_demo { get; set; }
        public string trial_end_date { get; set; }
        public string name { get; set; }
        public string badge_url { get; set; }
        public string logo_url { get; set; }
    }

    public class Organisation
    {
        public int id { get; set; }
        public string name { get; set; }
        public Game[] games { get; set; }
        public string finalized_signup_at { get; set; }
        public bool subscribed { get; set; }

        public Game GetGameByID(int id)
        {
            foreach (var game in games)
            {
                if (game.id == id)
                {
                    return game;
                }
            }
            return null;
        }
    }

    public class User
    {
        public int id { get; set; }
        public string name { get; set; }
        public string email { get; set; }
        public long signed_up { get; set; }
        public bool is_verified { get; set; }
        public Organisation[] organisations { get; set; }
        private Dictionary<int, int> organisationIndexByID { get; set; }

        public Organisation GetOrganisationByID(int id)
        {
            foreach (var org in organisations)
            {
                if (org.id == id)
                {
                    return org;
                }
            }
            return null;
        }
    }
}

namespace LootLocker.Extension.Responses
{

    public class GameResponse : LootLockerResponse
    {
        public Game game { get; set; }
    }

    public class Game : LootLockerResponse
    {
        public int id { get; set; }
        public string name { get; set; }
        public bool active { get; set; }
        public bool block_purchases { get; set; }
        public string domain_key { get; set; }
        public bool player_progression { get; set; }
        public bool sandbox_mode { get; set; }
        public bool soft_currency { get; set; }
        public string soft_currency_name { get; set; }
        public DateTime created_at { get; set; }
        public DateTime updated_at { get; set; }
        public int max_player_message_title_length { get; set; }
        public int max_player_message_summary_length { get; set; }
        public bool unique_player_names { get; set; }
        public object logo_url { get; set; }
        public object badge_url { get; set; }
        public int genre { get; set; }
    }

    public class LoginResponse : LootLockerResponse
    {

        public string mfa_key { get; set; }
        public string auth_token { get; set; }
        public User user { get; set; }
    }

    public class UserRoleResponse : LootLockerResponse
    {
        public string[] permissions { get; set; }
        public bool self { get; set; }
    }

    public class KeysResponse : LootLockerResponse
    {
        public KeyResponse[] api_keys { get; set; }
    }
    public class KeyResponse : LootLockerResponse
    {
        public string id { get; set; }
        public int game_id { get; set; }
        public string api_key { get; set; }
        public string api_type { get; set; }
        public string name { get; set; }
        public string created_at { get; set; }
        public string updated_at { get; set; }
    }

    /// <summary>
    /// What the admin extension needs to know about an API key after the list is rendered.
    ///
    /// The key's own <see cref="game_id"/> is authoritative for which game owns it. The game
    /// selector stores a game id from the user information payload, and that is not reliably the
    /// same id a key belongs to - guessing between the production and development ids is what made
    /// selecting a key fail with "the selected API key does not belong to this game".
    /// </summary>
    public class AdminApiKeyInfo
    {
        public string api_key;
        public string name;
        public int game_id;
    }

}
#endif