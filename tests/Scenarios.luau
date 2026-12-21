-- SPDX-License-Identifier: GPL-3.0-or-later
-- Run after Mock.luau and the enclosed Seaglass script in the same chunk.
local function check(ok, label)
    assert(ok, label .. " at " .. tostring(M.now) .. " ms. Last log: " .. (M.logs[#M.logs] or "(none)"))
end
local function step(seconds) M.tick(0.05, math.floor(seconds * 20 + 0.5)) end
local function grace(on, label) check(M.witness == on and M.reaction == on, label) end
local function settle()
    M.activeWitness, M.collision = false, false
    step(9)
    M.clear()
end

local style = "TASK::SET_DRIVE_TASK_DRIVING_STYLE"
local cruise = "TASK::SET_DRIVE_TASK_CRUISE_SPEED"
local reports = "LAW::_SUPPRESS_WITNESS_REPORTS_FOR_PED"
local adjacent = M.driver(3.2, 4, 10)
local rear = M.driver(0, -11, 20)
local pacing = M.driver(0, -16, 11)
local beside = M.driver(-3.2, -11, 20)
local protected = { M.player }
for _, opts in ipairs({ {pop=7}, {cop=true}, {player=true}, {siren=true}, {fleeing=true}, {dead=true} }) do
    local driver = M.driver(1, 6, 10, opts)
    table.insert(protected, driver)
end
for _, key in ipairs({"mission", "wanted"}) do
    M[key] = if key == "mission" then true else 2
    M.collision = true
    step(1)
    check(M.count(style) == 0 and M.count(cruise) == 0 and M.count(reports) == 0, key .. " guard")
    M[key] = if key == "mission" then false else 0
    M.collision = false
    M.clear()
end
step(9)
local a = M.entities[adjacent]
check(a.style == 786603 and a.aggression == 0 and a.ability == 1, "adjacent driver calming")
local changes = {}
for _, c in ipairs(M.calls) do
    if c.name == cruise and c.args[1] == rear then table.insert(changes, c.args[2]) end
end
check(#changes >= 2 and changes[1] >= 0 and changes[1] < 20, "reduce closing follower cruise")
check(changes[2] == 20, "restore approach speed after easing")
for _, h in ipairs({adjacent, pacing, beside}) do
    check(M.count(cruise, h) == 0, "avoid slowing adjacent or nonclosing traffic")
end
for _, h in ipairs(protected) do
    check(not M.entities[h].aggression and not M.entities[h].ability
        and not M.entities[h].style and not M.entities[h].cruise, "preserve protected driver")
end

settle()
M.collision = true
step(0.25)
grace(true, "low-speed contact")
step(1.95)
grace(true, "grace lasts through two seconds")
step(0.65)
grace(false, "grace expires while contact persists")
M.collision = false
step(0.4)
M.collision = true
step(0.4)
grace(false, "second contact inside cooldown")

settle()
M.entities[M.car].speed = 22
step(0.4)
M.entities[M.car].speed = 12
M.collision = true
step(1)
grace(false, "recent high speed blocks collision grace")

local player = M.entities[M.player]
player.vehicle, player.speed, M.entities[M.car].driver = M.zero, 2, M.zero
settle()
M.activeWitness = true
step(0.3)
grace(true, "on-foot witness rising edge")
step(9)
grace(false, "a held witness signal cannot retrigger")
settle()
M.activeWitness = true
step(0.3)
grace(true, "a new witness edge can retrigger")
M.shooting = true
step(0.2)
grace(false, "shooting immediately cancels grace")
M.shooting = false

for _, key in ipairs({"armed", "aiming", "jacking", "gettingIn", "melee", "shooting"}) do
    settle()
    M[key] = true
    step(0.3)
    M[key] = false
    M.activeWitness = true
    step(1)
    grace(false, "recent " .. key .. " guard")
end
settle()
player.speed = 10
M.activeWitness = true
step(0.5)
grace(false, "on-foot speed limit")
player.speed = 2
settle()
M.activeWitness = true
step(0.3)
grace(true, "grace before removal")
M.unload()
grace(false, "unload restores both suppression flags")
print("Seaglass offline traffic and grace scenarios passed")
