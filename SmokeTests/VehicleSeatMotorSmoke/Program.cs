using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var character = new SceneNode { Type = "Model", Name = "Character" };
var humanoid = new SceneNode { Type = "Humanoid", Name = "Humanoid", Health = 100, MaxHealth = 100 };
var root = new SceneNode { Type = "Part", Name = "HumanoidRootPart", Position = [0, 3, 0], Size = [2, 2, 2], Anchored = false };
character.Children.AddRange([humanoid, root]);
var seat = new SceneNode { Type = "VehicleSeat", Name = "Driver", Position = [0, 0, 0], Size = [2, 1, 2], Anchored = true, VehicleSeatMaxSpeed = 12, VehicleSeatTorque = 800, VehicleSeatTurnSpeed = 20 };
var chassis = new SceneNode { Type = "Part", Name = "Chassis", Position = [0, 0, 0], Size = [4, 1, 4], Anchored = false };
var wheel = new SceneNode { Type = "Part", Name = "Wheel", Position = [3, 0, 0], Size = [2, 2, 2], Anchored = false };
var chassisAttachment = new SceneNode { Type = "Attachment", Name = "ChassisAxle" };
var wheelAttachment = new SceneNode { Type = "Attachment", Name = "WheelAxle" };
chassis.Children.Add(chassisAttachment);
wheel.Children.Add(wheelAttachment);
var weld = new SceneNode { Type = "WeldConstraint", Name = "SeatWeld", Part0 = seat.Id, Part1 = chassis.Id, Enabled = true };
var hinge = new SceneNode { Type = "HingeConstraint", Name = "WheelMotor", Attachment0 = chassisAttachment.Id, Attachment1 = wheelAttachment.Id, HingeActuatorType = "Motor", Enabled = true, HingeAngularVelocity = 3, HingeMotorMaxAcceleration = 4 };
var steeringWheel = new SceneNode { Type = "Part", Name = "SteeringWheel", Position = [-3, 0, 0], Size = [2,2,2] };
var steeringAttachment0 = new SceneNode { Type = "Attachment", Name = "SteeringBase" };
var steeringAttachment1 = new SceneNode { Type = "Attachment", Name = "SteeringAxle" };
chassis.Children.Add(steeringAttachment0);
steeringWheel.Children.Add(steeringAttachment1);
var servo = new SceneNode { Type = "HingeConstraint", Name = "SteeringServo", Attachment0 = steeringAttachment0.Id, Attachment1 = steeringAttachment1.Id, HingeActuatorType = "Servo", Enabled = true, HingeTargetAngle = 7, HingeAngularSpeed = 8 };
scene.Workspace.Children.AddRange([character, seat, chassis, wheel, weld, hinge, steeringWheel, servo]);
var interaction = new SeatInteractionService(scene, humanoid, root);
seat.VehicleSeatDisabled = true;
if (interaction.Sit(seat, humanoid).Count != 0 || interaction.IsSeated || seat.Occupant != string.Empty)
    throw new Exception("Disabled VehicleSeat admitted an occupant.");
seat.VehicleSeatDisabled = false;
if (interaction.Sit(seat, humanoid).Count == 0 || !interaction.IsSeated) throw new Exception("VehicleSeat did not accept the humanoid.");
interaction.SetVehicleInput(2, -2);
var changed = interaction.UpdateVehicleMotorTargets();
if (!changed.Any(node => node.Id == hinge.Id)) throw new Exception("Vehicle motor did not update.");
if (seat.VehicleSeatAreHingesDetected != 2) throw new Exception($"Expected two detected hinges, got {seat.VehicleSeatAreHingesDetected}.");
if (Math.Abs(seat.VehicleSeatThrottleFloat) > .001f || Math.Abs(seat.VehicleSeatSteerFloat) > .001f) throw new Exception("Input was not applied during the physics pass.");
if (Math.Abs(hinge.HingeAngularVelocity - 12) > .001f || Math.Abs(hinge.HingeMotorMaxAcceleration - 800) > .001f) throw new Exception("Motor target did not use clamped seat speed/torque.");
if (Math.Abs(servo.HingeTargetAngle + 45) > .001f || Math.Abs(servo.HingeAngularSpeed - 20) > .001f)
    throw new Exception("Servo target did not use clamped steering and turn speed.");
interaction.SetVehicleInput(.5f, .25f);
changed = interaction.AfterPhysics();
if (Math.Abs(seat.VehicleSeatThrottleFloat - .5f) > .001f || Math.Abs(seat.VehicleSeatSteerFloat - .25f) > .001f) throw new Exception("Vehicle input was not reflected after physics.");
interaction.UpdateVehicleMotorTargets();
if (Math.Abs(servo.HingeTargetAngle - 11.25f) > .001f || Math.Abs(hinge.HingeAngularVelocity - 6) > .001f)
    throw new Exception("Fractional input failed to update wheel and steering targets.");
interaction.SetVehicleInput(0, 0);
interaction.BeforePhysics(true);
interaction.UpdateVehicleMotorTargets();
if (interaction.IsSeated || seat.Occupant != string.Empty || seat.VehicleSeatAreHingesDetected != 0) throw new Exception("Jump did not release VehicleSeat state.");
if (Math.Abs(hinge.HingeAngularVelocity - 3) > .001f || Math.Abs(hinge.HingeMotorMaxAcceleration - 4) > .001f) throw new Exception("Motor state was not restored after leaving seat.");
if (Math.Abs(servo.HingeTargetAngle - 7) > .001f || Math.Abs(servo.HingeAngularSpeed - 8) > .001f)
    throw new Exception("Servo state was not restored after leaving seat.");
Console.WriteLine("VehicleSeat motor smoke passed.");
