using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace AlumniPlatform.Models
{
    public enum GroupMemberRole
    {
        Owner,
        Admin,
        Member
    }

    public enum InvitationStatus
    {
        Pending,
        Accepted,
        Rejected
    }

    public enum JoinRequestStatus
    {
        Pending,
        Approved,
        Rejected
    }
}