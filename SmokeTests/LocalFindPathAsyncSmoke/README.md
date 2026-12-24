# PathfindingService.FindPathAsync

The pinned public API dump specifies a start Vector3, finish Vector3 and Path return; current Creator Hub lists it as deprecated: https://create.roblox.com/docs/reference/engine/classes/PathfindingService#FindPathAsync

Returns a freshly computed local Path using the same actual default parameters, route solver, waypoint data and lifecycle as CreatePath/ComputeAsync. The fixture compares both routes, checks independent instances, valid and invalid arguments, no route after floor removal, and connection cleanup on Destroy. This is the existing bounded synchronous local path solver; Roblox's asynchronous timing, exact navigation mesh, status enum representation and networking are not claimed.
