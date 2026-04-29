using System;
using System.ComponentModel.DataAnnotations.Schema;

namespace BaseCore.Entities
{
    [NotMapped]
    public class User
    {
        public int Id { get; set; }
        public byte RoleId { get; set; }
        public string UserName { get; set; } = "";
        public string Password { get; set; } = "";
        public byte[]? Salt { get; set; }
        public string Name { get; set; } = "";
        public string? Email { get; set; }
        public string? Phone { get; set; }
        public string? Position { get; set; }
        public string? Contact { get; set; }
        public string? Image { get; set; }
        public bool IsActive { get; set; }
        public bool IsVerified { get; set; }
        public int UserType { get; set; }
        public DateTime Created { get; set; }
        public DateTime Updated { get; set; }
    }
}
