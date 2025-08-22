using ChatApp.Models;

namespace ChatApp.Services
{
    public interface IChatService
    {
        // 消息相关
        Task<Message> CreateMessageAsync(Message message);
        Task<List<Message>> GetChatRoomMessagesAsync(int chatRoomId, int page = 1, int pageSize = 50);
        Task<Message?> GetMessageByIdAsync(int messageId);
        Task<bool> DeleteMessageAsync(int messageId, int userId);
        Task<Message?> EditMessageAsync(int messageId, int userId, string newContent);

        // 聊天室相关
        Task<ChatRoom> CreateChatRoomAsync(ChatRoom chatRoom);
        Task<ChatRoom?> GetChatRoomByIdAsync(int chatRoomId);
        Task<List<ChatRoom>> GetUserChatRoomsAsync(int userId);
        Task<ChatRoom?> CreatePrivateChatRoomAsync(int user1Id, int user2Id);
        Task<ChatRoom?> GetPrivateChatRoomAsync(int user1Id, int user2Id);
        
        // 聊天室成员管理
        Task<bool> AddUserToChatRoomAsync(int userId, int chatRoomId, ChatRoomRole role = ChatRoomRole.Member);
        Task<bool> RemoveUserFromChatRoomAsync(int userId, int chatRoomId);
        Task<bool> IsUserInChatRoomAsync(int userId, int chatRoomId);
        Task<List<User>> GetChatRoomMembersAsync(int chatRoomId);
        Task<bool> UpdateUserRoleInChatRoomAsync(int userId, int chatRoomId, ChatRoomRole newRole);

        // 消息已读状态
        Task MarkMessagesAsReadAsync(int userId, int chatRoomId, int lastMessageId);
        Task<Dictionary<int, DateTime?>> GetUserLastReadTimesAsync(int chatRoomId);
        Task<int> GetUnreadMessageCountAsync(int userId, int chatRoomId);

        // 搜索功能
        Task<List<Message>> SearchMessagesAsync(int chatRoomId, string searchTerm, int page = 1, int pageSize = 20);
        Task<List<ChatRoom>> SearchChatRoomsAsync(int userId, string searchTerm);
    }

    public interface IUserService
    {
        Task<User?> GetUserByIdAsync(int userId);
        Task<User?> GetUserByEmailAsync(string email);
        Task<User?> GetUserByUsernameAsync(string username);
        Task<User> CreateUserAsync(User user);
        Task<User?> UpdateUserAsync(int userId, User updatedUser);
        Task<bool> DeleteUserAsync(int userId);
        Task UpdateUserConnectionAsync(int userId, string? connectionId, bool isOnline);
        Task<List<User>> SearchUsersAsync(string searchTerm, int currentUserId, int page = 1, int pageSize = 20);
        Task<bool> ValidateUserCredentialsAsync(string email, string password);
        Task<List<User>> GetOnlineUsersAsync();
    }
}