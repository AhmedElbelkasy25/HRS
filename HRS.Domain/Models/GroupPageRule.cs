namespace HRS.Domain.Models
{
    public class GroupPageRule
    {
        public int Id { get; set; }
        public bool CanAdd { get; set; }
        public bool CanDelete { get; set; }
        public bool CanView { get; set; }
        public bool CanEdit { get; set; }

        public int GroupRuleId { get; set; }
        public GroupRule GroupRule { get; set; } = null!;
        public int PageId { get; set; }

        public Page Page { get; set; } = null!;
    }
}
