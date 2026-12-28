namespace Towline.Deployment
{
    public enum DeployMode
    {
        /// <summary>Plants by itself when the unit stops and packs up when it is driven off.</summary>
        Automatic,
        /// <summary>Planted for as long as the deploy key or button is held.</summary>
        Hold
    }
}
