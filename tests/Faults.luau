-- SPDX-License-Identifier: GPL-3.0-or-later
-- Run in a fresh mock instance.
local function tick(n) M.tick(0.05, n or 1) end
local function reset()
    M.activeWitness, M.collision = false, false
    tick(180)
    M.clear()
end
local reports = "LAW::_SUPPRESS_WITNESS_REPORTS_FOR_PED"
local reactions = "LAW::_SUPPRESS_LAW_REACTIONS_TO_PED"
local style = "TASK::SET_DRIVE_TASK_DRIVING_STYLE"
local cruise = "TASK::SET_DRIVE_TASK_CRUISE_SPEED"
local driver, car = M.driver(0,-14,21)
local stale, gone = M.driver(1,6,12)
M.entities[gone].exists = false
local patrol = M.driver(2,7,12,{pop=2})
local moving = M.driver(3,10,12,{pop=6})
local parked = M.driver(3,12,0,{pop=6})
local mixed = M.driver(3,12,12,{pop=6})
M.entities[mixed].pop = 7
local cross = M.driver(2,7,8,{fx=1,fy=0})
local overhead = M.driver(1,7,8,{z=6})
M.fail.memory = true
tick(8)
assert(M.count(style)==0, "missing array must be harmless")
M.fail.memory = nil
tick(8)
assert(M.count(style,driver)>0 and M.count(cruise,driver)==1)
assert(M.count(style,moving)==1,"moving civilian pair from 1.0.2.1")
for _,h in ipairs({stale,patrol,cross,overhead,parked,mixed}) do assert(M.count(style,h)==0) end
M.entities[car].driver = M.zero
tick(35)
assert(M.count(cruise,driver)==1, "no cruise restore into a different task")
M.entities[car].driver = driver
reset()
M.collision = true
M.fail[reports] = true
tick()
assert(not M.reaction and not M.witness,"partial failure must roll back")
M.fail[reports] = nil
tick()
assert(M.last(reports).args[2] == false, "retry failed reset")
for _,guard in ipairs({"wanted","mission","story"}) do
    reset()
    M.collision = true
    tick()
    assert(M.reaction and M.witness)
    if guard == "story" then M.fail.story = true
    elseif guard == "mission" then M.mission = true
    else M.wanted = 1 end
    tick()
    assert(not M.reaction and not M.witness, guard .. " must release")
    M.fail.story, M.mission, M.wanted = false,false,0
end
reset()
M.activeWitness = true
tick()
local old = M.player
assert(M.entities[old].reaction and M.entities[old].witness)
M.player = M.ped(10,10,{player=true})
tick()
assert(not M.entities[old].reaction and not M.entities[old].witness, "release on player switch")
assert(not next(M.unknown))
print("Seaglass fault, guard and cleanup tests passed")
