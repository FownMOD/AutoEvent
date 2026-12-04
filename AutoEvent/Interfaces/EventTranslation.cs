namespace AutoEvent.Interfaces
{
    public class EventTranslation
    {
        public EventTranslation() { }

        public virtual string Name { get; set; }
        public virtual string Description { get; set; }
        public virtual string CommandName { get; set; }

        public void CopyProperties(EventTranslation translation)
        {
            this.Name = translation.Name;
            this.Description = translation.Description;
            this.CommandName = translation.CommandName;
        }
    }
}
