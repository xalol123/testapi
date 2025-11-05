public class Utils
{
    public bool IsStringInteger(string str)
    {
        if (String.IsNullOrEmpty(str) || String.IsNullOrWhiteSpace(str))
            return false;
        foreach (char c in str)
        {
            if (c < '0' || c > '9')
                return false;
        }
        return true;
    }
}
