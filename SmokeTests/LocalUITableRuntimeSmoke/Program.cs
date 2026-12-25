using BullerStudio.Models; using BullerStudio.Services;
var project=new GameProject();var panel=new SceneNode{Type="Frame",Name="Panel"};var layout=new SceneNode{Type="UITableLayout",Name="Table",TableColumns=2,LayoutSpacing=5};panel.Children.Add(layout);project.Gui.Children[0].Children.Add(panel);
var script=new GameScript{Source="""
local t=game.StarterGui.ScreenGui.Panel.Table
assert(t.TableColumns==2 and t.LayoutSpacing==5 and t.MajorAxis==Enum.TableMajorAxis.RowMajor and t.Padding==UDim2.new(),"UITable defaults")
t.TableColumns=3
assert(t.TableColumns==3 and t:GetProperty("TableColumns")==3,"direct TableColumns assignment")
t.LayoutSpacing=7
assert(t.LayoutSpacing==7 and t:GetProperty("LayoutSpacing")==7,"direct LayoutSpacing assignment")
t:SetProperty("TableColumns",4)
assert(t.TableColumns==4,"SetProperty TableColumns")
local changes=0;t:GetPropertyChangedSignal("Padding"):Connect(function(...) assert(select("#",...)==0);changes=changes+1 end)
t.Padding=UDim2.new(.1,4,.2,6)
assert(t.Padding==UDim2.new(.1,4,.2,6) and changes==1,"direct Padding assignment")
t.Padding=UDim2.new(.1,4,.2,6);assert(changes==1)
assert(not pcall(function() t.MajorAxis="bad" end))
t.MajorAxis=Enum.TableMajorAxis.ColumnMajor
assert(t.MajorAxis=="ColumnMajor" and t:GetProperty("MajorAxis")=="ColumnMajor","direct MajorAxis assignment")
local clone=t:Clone();assert(clone.TableColumns==4 and clone.LayoutSpacing==7 and clone.MajorAxis=="ColumnMajor" and clone.Padding==t.Padding,"UITable clone")
print("LOCAL_UI_TABLE_RUNTIME_OK")
"""};project.Scripts.Add(script);var logs=new List<string>();var runtime=new LuaXRuntime(project,output:logs.Add);runtime.Run(script.Id);runtime.Update(.05f);if(!logs.Contains("LOCAL_UI_TABLE_RUNTIME_OK"))throw new Exception(string.Join("\n",logs));
var folder=Path.Combine(Path.GetTempPath(),"buller-table-"+Guid.NewGuid().ToString("N"));project.ProjectPath=folder;
try { await GameProjectStore.SaveAsync(project); var loaded=await GameProjectStore.LoadAsync(folder); var saved=GameProjectStore.Flatten(loaded).Single(n=>n.Id==layout.Id); if(saved.TableMajorAxis!="ColumnMajor"||saved.TableColumns!=4||Math.Abs(saved.TablePaddingScale[0]-.1f)>.0001||Math.Abs(saved.TablePadding[1]-6)>.0001) throw new Exception("UITable persistence lost official properties"); }
finally { if(Directory.Exists(folder))Directory.Delete(folder,true); }
Console.WriteLine("LOCAL_UI_TABLE_RUNTIME_OK");
