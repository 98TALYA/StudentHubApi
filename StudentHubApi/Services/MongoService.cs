using MongoDB.Driver;
using StudentHubApi.Models;

namespace StudentHubApi.Services
{
    public class MongoService
    {
        private readonly IMongoCollection<AppUser> _users;
        public MongoService(IConfiguration config)
        {
            var client = new MongoClient(config["Mongo:ConnectionString"]);
            var database = client.GetDatabase("StudentHub");
            _users = database.GetCollection<AppUser>("Users");
        }
        public async Task<AppUser> GetByGithubId(string githubId)
        {
            return await _users.Find(u => u.GithubId == githubId).FirstOrDefaultAsync();
        }
        public async Task Create(AppUser user)
        {
            await _users.InsertOneAsync(user);
        }
        public async Task Update(AppUser user)
        {
            await _users.ReplaceOneAsync(u => u.Id == user.Id, user);
        }
        public async Task<AppUser> GetByRefreshToken(string refreshToken)
        {
            return await _users.Find(u => u.RefreshToken == refreshToken).FirstOrDefaultAsync();
        }
    }
}
