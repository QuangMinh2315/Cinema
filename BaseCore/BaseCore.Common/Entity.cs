using System;

namespace BaseCore.Common
{
    public class Entity
    {
        public string Id { get; set; } = Guid.NewGuid().ToString("N");

        public DateTime CreatedDateTime { get; set; } = new DateTime();
        public string CreatedUser { get; set; }
    }
}
