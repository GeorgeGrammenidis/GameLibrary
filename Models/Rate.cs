namespace GameLibrary.Models
{
    public class Rate
    {
        public int user_id { get; set; }
        public int game_id { get; set; }
        public int score { get; set; }
        public string? review { get; set; }
    }
}
