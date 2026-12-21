-- SPDX-License-Identifier: GPL-3.0-or-later
-- The harness passes EXPECT_TRAFFIC and EXPECT_POLICE independently.
local driver = M.driver(0, -11, 20)
M.tick(0.05, 180)
M.collision = true
M.tick(0.05, 5)
assert((M.count("PED::GET_PED_NEARBY_VEHICLES") > 0) == EXPECT_TRAFFIC, "traffic reads")
assert((M.count("TASK::SET_DRIVE_TASK_DRIVING_STYLE", driver) > 0) == EXPECT_TRAFFIC, "driver changes")
assert((M.count("TASK::SET_DRIVE_TASK_CRUISE_SPEED", driver) > 0) == EXPECT_TRAFFIC, "cruise changes")
assert((M.count("LAW::ARE_WITNESSES_ACTIVE") > 0) == EXPECT_POLICE, "police reads")
assert(M.reaction == EXPECT_POLICE and M.witness == EXPECT_POLICE, "police response")
M.tick(0.05, 53)
assert(not M.reaction and not M.witness, "grace period expired")
if not EXPECT_TRAFFIC and not EXPECT_POLICE then
    assert(#M.calls == 0 and #M.logs == 0, "inactive settings made native calls")
end
assert(next(M.unknown) == nil, "unknown native")
print("PASS", "traffic", EXPECT_TRAFFIC, "police", EXPECT_POLICE)
