// Result of a single action on an abnormality.
public enum WorkReaction
{
    Success, // always gives a box
    Neutral, // 50/50 for a box
    Failure  // gives nothing
}


// Rating of a whole work session, from boxes gained / actions taken.
public enum WorkRating
{
    Good,    // 66% or higher
    Neutral, // between 33% and 66%
    Bad      // 33% or lower
}
