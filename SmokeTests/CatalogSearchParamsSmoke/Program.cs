using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
var lua=new GameScript {Source="""
    assert(type(CatalogSearchParams)=="table","CatalogSearchParams absent")
    local p=CatalogSearchParams.new()
    assert(typeof(p)=="CatalogSearchParams" and p.SearchKeyword=="" and p.MinPrice==0 and p.MaxPrice==2147483647)
    assert(p.SortType==Enum.CatalogSortType.Relevance and p.SortAggregation==Enum.CatalogSortAggregation.AllTime)
    assert(p.CategoryFilter==Enum.CatalogCategoryFilter.None and p.SalesTypeFilter==Enum.SalesTypeFilter.All)
    assert(p.CreatorType==Enum.CreatorTypeFilter.All and p.CreatorName=="" and p.CreatorId==0 and p.Limit==30 and not p.IncludeOffSale)
    assert(#p.BundleTypes==0 and #p.AssetTypes==0)
    assert(typeof(Enum.BundleType.Animations)=="EnumItem" and Enum.BundleType.Animations.Value==2 and Enum.BundleType.Animations.Name=="Animations")
    assert(Enum.AvatarAssetType.BackAccessory.Value==46 and Enum.AvatarAssetType.BackAccessory.EnumType==Enum.AvatarAssetType)
    local items=Enum.BundleType:GetEnumItems()
    assert(#items==5 and items[1]==Enum.BundleType.BodyParts)
    p.SearchKeyword="  ø😀  "; p.MinPrice=5; p.MaxPrice=900; p.CreatorName=" Example "; p.CreatorId=123456789
    p.SortType=Enum.CatalogSortType.MostFavorited; p.SortAggregation=Enum.CatalogSortAggregation.PastMonth
    p.CategoryFilter=Enum.CatalogCategoryFilter.CommunityCreations; p.SalesTypeFilter=Enum.SalesTypeFilter.Collectibles
    p.CreatorType=Enum.CreatorTypeFilter.Group; p.IncludeOffSale=true; p.Limit=120
    local input={Enum.BundleType.Animations,Enum.BundleType.BodyParts}
    p.BundleTypes=input
    input[1]=Enum.BundleType.Shoes
    p.AssetTypes={Enum.AvatarAssetType.BackAccessory,Enum.AvatarAssetType.HairAccessory}
    assert(p.BundleTypes[1]==Enum.BundleType.Animations and p.BundleTypes[2]==Enum.BundleType.BodyParts)
    assert(p.AssetTypes[1]==Enum.AvatarAssetType.BackAccessory and p.AssetTypes[2]==Enum.AvatarAssetType.HairAccessory)
    assert(not pcall(function() p.BundleTypes[1]=Enum.BundleType.Shoes end))
    assert(not pcall(rawset,p.BundleTypes,1,Enum.BundleType.Shoes))
    assert(not pcall(table.insert,p.BundleTypes,Enum.BundleType.Shoes))
    assert(not pcall(function() p.AssetTypes={Enum.BundleType.Animations} end))
    assert(not pcall(function() p.BundleTypes={[1]=Enum.BundleType.Animations,[3]=Enum.BundleType.Shoes} end))
    assert(not pcall(function() p.SortType=Enum.CatalogSortAggregation.AllTime end))
    assert(not pcall(function() p.SortType="Relevance" end))
    assert(not pcall(rawset,Enum.BundleType.Animations,"Value",999) and Enum.BundleType.Animations.Value==2)
    assert(not pcall(function() p.Limit=50 end) and p.Limit==120)
    assert(not pcall(function() p.MinPrice=-1 end) and not pcall(function() p.CreatorId=1.5 end))
    assert(not pcall(function() p.IncludeOffSale=1 end) and not pcall(function() p.SearchKeyword={} end))
    assert(not pcall(function() p.Unknown=1 end) and not pcall(rawset,p,"MinPrice",100))
    local fresh=CatalogSearchParams.new()
    assert(fresh.SearchKeyword=="" and #fresh.AssetTypes==0 and fresh.CreatorId==0 and fresh.Limit==30)
    assert(p.SearchKeyword=="  ø😀  " and p.MinPrice==5 and p.MaxPrice==900 and p.IncludeOffSale and p.CreatorName==" Example ")
    assert(not pcall(CatalogSearchParams.new,1))
    print("CATALOG_SEARCH_PARAMS_OK")
    """};
scene.Scripts.Add(lua);
var logs=new List<string>();
var runtime=new LuaXRuntime(scene, output: logs.Add);
runtime.Run(lua.Id);
if (!logs.Contains("CATALOG_SEARCH_PARAMS_OK")) throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("CATALOG_SEARCH_PARAMS_OK");
