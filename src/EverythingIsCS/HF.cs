namespace EverythingIsCS;

/// <summary>
/// A hereditarily finite tree (or set) is represented as a node that carries a (possibly empty) list of children.
/// (This corresponds to Haskell’s: data T = H [T])
/// </summary>
public class HF
{
    public List<HF> Children { get; }

    public HF(List<HF> children)
    {
        Children = children;
    }

    public override string ToString()
    {
        var inner = string.Join(",", Children.Select(c => c.ToString()));
        if(inner == "") {
            return "H";
        }
        return "H(" + inner + ")";
    }

    public override bool Equals(object obj)
    {
        return obj is HF other && Children.SequenceEqual(other.Children);
    }

    public override int GetHashCode()
    {
        int hash = 17;
        foreach (var child in Children)
            hash = hash * 23 + child.GetHashCode();
        return hash;
    }
	
    public object ToDump() => this.ToString();
}