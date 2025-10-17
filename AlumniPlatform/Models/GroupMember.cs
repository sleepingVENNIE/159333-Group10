using AlumniPlatform.Models;
using System;

public class GroupMember
{
    public int Id { get; set; }
    public int GroupId { get; set; }
    public virtual ChatGroup Group { get; set; }

    public string UserId { get; set; }
    public virtual ApplicationUser User { get; set; }

    // 新增：成员角色（Owner/Admin/Member）
    //public string Role { get; set; } = "Member"; // 默认普通成员
    public GroupMemberRole Role { get; set; } = GroupMemberRole.Member;

}
