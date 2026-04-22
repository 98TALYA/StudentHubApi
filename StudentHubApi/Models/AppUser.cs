using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace StudentHubApi.Models
{
    public class AppUser
    {
        [BsonId]
        public ObjectId Id { get; set; }

        public string GithubId { get; set; }  
        public string Name { get; set; }    
        public string Email { get; set; }
        public string RefreshToken { get; set; }
        public DateTime RefreshTokenExpiryTime { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    }
}
