# Humanoid.Seated

Creator Hub documents Seated(active: boolean,currentSeatPart: BasePart) and SeatPart referring to the actual Seat or VehicleSeat while seated, nil otherwise: https://create.roblox.com/docs/reference/engine/classes/Humanoid#Seated

This local signal observes actual attached Seat/VehicleSeat.Occupant identities at the existing post-physics humanoid pass after host property synchronization. It sends true with the current live seat or false with nil on exit; a completed transfer between two seats is an exit then an entry even when the generic Humanoid state remains Seated. It establishes an initial baseline without synthetic activation and prunes detached humanoids. It leaves seat interaction, vehicle motion, existing state and locomotion untouched; no native input/launch, networking, or exact Roblox event scheduling claim.

The actual headless fixture drives SeatInteractionService.Sit and BeforePhysics and synchronizes the actual host seat/root properties, checking exact argument count and identity, same-seat dedupe, rejected disabled seat, transfer, exit, destruction, disabled seat release, initial seated baseline, off-world stale occupancy, detached/reattached same seat, disabled owner and stale connection cleanup.
