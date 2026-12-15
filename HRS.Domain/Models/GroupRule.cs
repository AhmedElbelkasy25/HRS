namespace HRS.Domain.Models
{
    public class GroupRule
    {
     
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public ICollection<GroupPageRule> GroupPageRules { get; set; } = [];
    }
}
