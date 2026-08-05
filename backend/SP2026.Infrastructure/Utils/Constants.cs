namespace SP2026.Infrastructure.Utils;

public static class Constants
{
    public static class User
    {
        public const int NameMaxLength = 20;
        public const int PasswordHashMaxLength = 70;
        public const int EmailMaxLength = 254;
    }
    public static class Comment
    {
        public const int ContentMaxLength = 255;
    }

    public static class Image
    {
        public const int PathMaxLength = 255;
    }

    public static class Report
    {
        public const int LocationMaxLength = 150;
        public const int DescriptionMaxLength = 255;
        public const int TitleMaxLength = 255;
    }

    public static class ContactForm
    {
        public const int NameMaxLength = 20;
        public const int EmailMaxLength = 254;
        public const int TitleMaxLength = 255;
        public const int MessageMaxLength = 1000;
    }
}
