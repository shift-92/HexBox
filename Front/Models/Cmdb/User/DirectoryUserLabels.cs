using DirectoryUser = Common.Models.User.User;

namespace Front;

internal static class DirectoryUserLabels
{
    extension(DirectoryUser user)
    {
        public string Name => user.ReadableName(_ => true);

        public string ReadableFullName(Func<string, bool> read) =>
            DirectoryUser.FormatFullName(
                read(nameof(user.LastName)) ? user.LastName : null,
                read(nameof(user.FirstName)) ? user.FirstName : null,
                read(nameof(user.MiddleName)) ? user.MiddleName : null);

        public string ReadableName(Func<string, bool> read)
        {
            var name = user.ReadableFullName(read);
            return name.Length > 0 || !read(nameof(user.Login)) ? name : user.Login;
        }

        public string MemberLabel(Func<string, bool> read)
        {
            var label = user.ReadableName(read);
            if (read(nameof(user.Login)) && !string.IsNullOrEmpty(user.Login) && label != user.Login) label += $" ({user.Login})";
            if (string.IsNullOrWhiteSpace(label)) label = user.Id.ToString();
            return (read(nameof(user.Disable)) && user.Disable || read(nameof(user.Deleted)) && user.Deleted) ? "[X] " + label : label;
        }
    }
}
