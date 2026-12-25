# Beam and Trail attachment cleanup smoke

Verifies that destroying an attachment clears live `Beam.Attachment0/1` and `Trail.Attachment0/1` references, updates the exposed instance value to nil, and fires the corresponding property-changed signal exactly once. This is local object/reference lifecycle behavior only; it does not claim Roblox renderer or native physics parity.
