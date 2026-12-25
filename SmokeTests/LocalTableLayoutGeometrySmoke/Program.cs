using BullerStudio.Services;
static void Near(double a,double b,string name){if(Math.Abs(a-b)>1e-6)throw new Exception($"{name}: {a} != {b}");}
var pad=LocalTableLayoutGeometry.ResolvePadding([.1f,.2f],[4,6],200,100);Near(pad.Horizontal,24,"horizontal padding");Near(pad.Vertical,26,"vertical padding");
var row=LocalTableLayoutGeometry.Cell(2,5,2,"RowMajor");if(row!=(0,1))throw new Exception("row-major cell");
var column=LocalTableLayoutGeometry.Cell(2,5,2,"ColumnMajor");if(column!=(0,2))throw new Exception("column-major cell");
var rows=LocalTableLayoutGeometry.Rows([10,20,50],2,5,"RowMajor");if(!rows.Heights.SequenceEqual([20d,50d])||!rows.Offsets.SequenceEqual([0d,25d]))throw new Exception("row-major rows");Near(rows.Extent,75,"row extent");
var columnRows=LocalTableLayoutGeometry.Rows([10,20,50],2,5,"ColumnMajor");if(!columnRows.Heights.SequenceEqual([50d,20d])||!columnRows.Offsets.SequenceEqual([0d,55d]))throw new Exception("column-major rows");Near(columnRows.Extent,75,"column extent");
Console.WriteLine("LOCAL_TABLE_LAYOUT_GEOMETRY_OK");
