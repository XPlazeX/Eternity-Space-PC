using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

[CreateAssetMenu(fileName = "Compatible Rule Tile", menuName = "2D/Tiles/Compatible Rule Tile")]
public sealed class CompatibleRuleTile : RuleTile
{
    [Tooltip("Tiles in this list are treated as this Rule Tile by existing This/Not This rules.")]
    public List<TileBase> compatibleTiles = new();

    public override bool RuleMatch(int neighbor, TileBase tile)
    {
        if (neighbor == TilingRule.Neighbor.This)
            return IsCompatible(tile) || base.RuleMatch(neighbor, tile);

        if (neighbor == TilingRule.Neighbor.NotThis)
            return !RuleMatch(TilingRule.Neighbor.This, tile);

        return base.RuleMatch(neighbor, tile);
    }

    private bool IsCompatible(TileBase tile)
    {
        if (tile is RuleOverrideTile overrideTile)
            tile = overrideTile.m_InstanceTile;

        return tile != null && compatibleTiles.Contains(tile);
    }
}
