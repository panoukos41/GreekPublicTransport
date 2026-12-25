namespace GPT.Common;

/// <summary>
/// The well-known problems of the app.
/// </summary>
public static class Problems
{
    private static readonly Problem notFound = Problem.New("NotFound", 404, "The resource was not found.");

    extension(Problem)
    {
        /// <summary>
        /// An unknown id; each occurrence sets its <see cref="Problem.Detail"/>.
        /// </summary>
        public static Problem NotFound => notFound;
    }
}
