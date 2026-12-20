using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public sealed class BaseStationModularArtTests
{
    [Test] public void ElevenRuntimeCopiesRetainDeliveredCanvasesAndNativeImportSettings()
    {
        string source="ArtTools/Aseprite/Output/43_BaseStationModularTrial/Exports/";
        var files=Directory.GetFiles(source,"*.png");Assert.That(files.Length,Is.EqualTo(11));
        foreach(var file in files)
        {
            string path=BaseStationBlockout.ModularArtRoot+Path.GetFileName(file);
            Assert.That(File.ReadAllBytes(path),Is.EqualTo(File.ReadAllBytes(file)),path);
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            Assert.That(importer.spritePixelsPerUnit,Is.EqualTo(32));Assert.That(importer.filterMode,Is.EqualTo(FilterMode.Point));
            Assert.That(importer.mipmapEnabled,Is.False);Assert.That(importer.textureCompression,Is.EqualTo(TextureImporterCompression.Uncompressed));
            Assert.That(importer.alphaIsTransparency,Is.True);
            var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(path);var texture=sprite.texture;
            Assert.That(sprite.rect.size,Is.EqualTo(new Vector2(texture.width,texture.height)));
            Assert.That(sprite.pivot,Is.EqualTo(sprite.rect.size/2));
        }
    }
    [TestCase(BaseStationBlockout.Station,"station")]
    [TestCase(BaseStationBlockout.BaseA,"base")]
    [TestCase(BaseStationBlockout.BaseB,"base")]
    [TestCase(BaseStationProductionPromotion.Station,"station")]
    [TestCase(EnemyRosterAuthoring.BaseA,"base")]
    [TestCase(EnemyRosterAuthoring.BaseB,"base")]
    public void ReloadedMeshesUseNativeTexelsAndExactNonOverlappingWallUnion(string path,string id)
    {
        var root=PrefabUtility.LoadPrefabContents(path);
        try
        {
            var layout=BaseStationBlockout.ReadLayout(id);var pixels=new HashSet<Vector2Int>();var texturesUsed=new HashSet<string>();
            foreach(Transform child in root.transform.Find("BlockoutGeometry"))
            {
                bool wall=child.name.Contains("_wall_");var filter=child.GetComponent<MeshFilter>();var mesh=filter.sharedMesh;var renderer=child.GetComponent<MeshRenderer>();
                Assert.That(EditorUtility.IsPersistent(mesh),Is.True);Assert.That(renderer.enabled,Is.True);
                Assert.That(renderer.sortingLayerName,Is.EqualTo("Default"));Assert.That(renderer.sortingOrder,Is.EqualTo(wall?2:-4));
                Assert.That(mesh.subMeshCount,Is.EqualTo(renderer.sharedMaterials.Length));
                Assert.That(mesh.colors.All(c=>c==Color.white),Is.True,"No legacy flat color tint");
                var v=mesh.vertices;var uv=mesh.uv;
                for(int sub=0;sub<mesh.subMeshCount;sub++)
                {
                    var material=renderer.sharedMaterials[sub];var texture=material.mainTexture as Texture2D;
                    Assert.That(EditorUtility.IsPersistent(material),Is.True);Assert.That(texture,Is.Not.Null);
                    Assert.That(material.shader.name,Is.EqualTo("Sprites/Default"));
                    Assert.That(AssetDatabase.GetAssetPath(texture),Does.StartWith(BaseStationBlockout.ModularArtRoot));
                    var triangles=mesh.GetTriangles(sub);if(triangles.Length>0)texturesUsed.Add(texture.name);
                    for(int i=0;i<triangles.Length;i+=6)
                    {
                        int a=triangles[i],b=a+1,c=a+2,d=a+3;
                        foreach(int edge in new[]{b,d})
                        {
                            float world=Vector3.Distance(child.TransformPoint(v[a]),child.TransformPoint(v[edge]));
                            float texels=Vector2.Scale(uv[a]-uv[edge],new Vector2(texture.width,texture.height)).magnitude;
                            Assert.That(world*32,Is.EqualTo(texels).Within(.002),child.name+" stretched texels");
                        }
                        if(!wall)continue;
                        int x0=Mathf.RoundToInt(v[a].x*32),x1=Mathf.RoundToInt(v[c].x*32),y0=Mathf.RoundToInt(v[c].y*32),y1=Mathf.RoundToInt(v[a].y*32);
                        for(int y=y0;y<y1;y++)for(int x=x0;x<x1;x++)
                        {
                            Assert.That(pixels.Add(new Vector2Int(x,y)),Is.True,"Double rendered wall pixel");
                            float wx=(x+.5f)/32,wy=(y+.5f)/32;
                            Assert.That(layout.walls.Any(r=>wx>=r.xMin&&wx<r.xMax&&wy>=r.yMin&&wy<r.yMax),Is.True,"Art protrudes beyond wall union");
                            float tx=(x+.5f-x0)/(x1-x0),ty=(y1-y-.5f)/(y1-y0);
                            var sample=uv[a]+(uv[b]-uv[a])*tx+(uv[d]-uv[a])*ty;
                            Assert.That(texture.GetPixel(Mathf.FloorToInt(sample.x*texture.width),Mathf.FloorToInt(sample.y*texture.height)).a,Is.GreaterThan(.5),"Transparent padding stretched into solid wall");
                        }
                    }
                }
            }
            foreach(var r in layout.walls)for(int y=Mathf.RoundToInt(r.yMin*32);y<Mathf.RoundToInt(r.yMax*32);y++)for(int x=Mathf.RoundToInt(r.xMin*32);x<Mathf.RoundToInt(r.xMax*32);x++)
                Assert.That(pixels.Contains(new Vector2Int(x,y)),Is.True,"Wall silhouette gap");
            Assert.That(texturesUsed.Count,Is.EqualTo(id=="station"?5:6),"All delivered module kinds must contribute real bound triangles");
        }
        finally {PrefabUtility.UnloadPrefabContents(root);}
    }
}
