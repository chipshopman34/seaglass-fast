-- SPDX-License-Identifier: GPL-3.0-or-later
-- Offline Seaglass test fixture. Concatenate with 'do ...script... end' and the test body.
-- No host access. Simulated positions remain fixed until the test moves the entities.
local M = {
    entities = {}, vehicles = {}, peds = {}, calls = {}, logs = {}, unknown = {},
    fail = {}, missing = {}, override = {}, memory = {}, down = {}, pressed = {},
    now = 0, available = true, mission = false, wanted = 0, incident = false,
    armed = false, aiming = false, shooting = false, melee = false,
    gettingIn = false, jacking = false, collision = false, activeWitness = false,
    witness = false, reaction = false, witnessesSuppressed = false, agitation = false,
    zero = string.rep("\0", 16),
}
local vise = {}
do
    local ticks, unloads, handlers, hashes, names = {}, {}, {}, {}, {}
    local serial = 0
    local function valid(h)
        return type(h) == "string" and #h == 16 and h ~= M.zero
    end

    local function spawn(kind, x, y, opts)
        serial += 1
        local b = buffer.create(16)
        buffer.writeu32(b, 0, serial)
        buffer.writeu32(b, 8, 0x13572468)
        local h = buffer.tostring(b)
        local e = {
            kind = kind, x = x or 0, y = y or 0, z = 0, fx = 0, fy = 1, fz = 0,
            speed = 0, pop = 5, exists = true, dead = false, cop = false,
            combat = false, fleeing = false, player = false, siren = false,
            vehicle = M.zero, driver = M.zero, collision = false,
        }
        for k, v in pairs(opts or {}) do e[k] = v end
        M.entities[h] = e
        table.insert(if kind == "ped" then M.peds else M.vehicles, h)
        return h
    end

    function M.ped(x, y, opts)
        return spawn("ped", x, y, opts)
    end

    function M.vehicle(x, y, speed, opts)
        local h = spawn("vehicle", x, y, opts)
        M.entities[h].speed = speed or M.entities[h].speed
        return h
    end

    function M.driver(x, y, speed, opts)
        local p = M.ped(x, y, opts)
        local v = M.vehicle(x, y, speed, opts)
        M.entities[p].vehicle = v
        M.entities[p].speed = M.entities[v].speed
        M.entities[v].driver = p
        return p, v
    end

    M.player, M.car = M.driver(0, 0, 12)
    M.entities[M.player].player = true
    M.entities[M.player].pop = 8

    local function entity(h)
        local e = M.entities[h]
        assert(e and e.exists, "mock native received a stale or unknown entity")
        return e
    end

    -- The synthetic addresses index only our own buffers. A read always returns a copy.
    -- The game's array stores a 64-bit count, followed at byte 40 by 16-byte handles.
    local function nearby(list, h, out, address)
        entity(h)
        local count = 0
        local data = buffer.create(40 + #list * 16)
        for _, item in ipairs(list) do
            if item ~= h then
                buffer.writestring(data, 40 + count * 16, item)
                count += 1
            end
        end
        buffer.writeu32(data, 16, count)
        M.memory[address] = data
        buffer.writeu32(out, 0, address % 4294967296)
        buffer.writeu32(out, 4, math.floor(address / 4294967296))
    end

    vise.memory = { read = function(address, size)
        if M.fail.memory then return nil end
        local a = tonumber(address)
        if not a or a < 1 or a % 1 ~= 0 or type(size) ~= "number"
            or size < 1 or size > 4096 or size % 1 ~= 0 then return nil end
        for base, data in pairs(M.memory) do
            local offset = a - base
            if offset >= 0 and offset + size <= buffer.len(data) then
                local copy = buffer.create(size)
                buffer.copy(copy, 0, data, offset, size)
                return copy
            end
        end
        return nil
    end }

    local function bind(name, fn)
        handlers[name] = fn
    end
    local function get(field)
        return function(h) return entity(h)[field] end
    end
    local function set(field)
        return function(h, value) entity(h)[field] = value end
    end
    local function state(field)
        return function() return M[field] end
    end
    local function toggle(field)
        return function(h, on)
            entity(h)[field] = on
            if h == M.player then M[field] = on end
        end
    end
    bind("PLAYER::PLAYER_PED_ID", state("player"))
    bind("PLAYER::PLAYER_ID", function() return 0 end)
    bind("PLAYER::GET_PLAYER_WANTED_LEVEL", state("wanted"))
    bind("PLAYER::IS_PLAYER_FREE_AIMING", state("aiming"))
    bind("PLAYER::IS_PLAYER_FREE_AIMING_AT_ENTITY", state("aiming"))
    bind("WEAPON::IS_PED_ARMED", state("armed"))
    bind("PED::IS_PED_SHOOTING", state("shooting"))
    bind("PED::IS_PED_JACKING", state("jacking"))
    bind("PED::IS_PED_GETTING_INTO_A_VEHICLE", state("gettingIn"))
    bind("PED::IS_PED_IN_MELEE_COMBAT", state("melee"))
    bind("PED::IS_PED_IN_COMBAT", get("combat"))
    bind("PED::IS_PED_FLEEING", get("fleeing"))
    bind("PED::IS_PED_A_PLAYER", get("player"))
    bind("PED::_IS_PED_A_COP", get("cop"))
    bind("PED::IS_PED_IN_ANY_VEHICLE", function(h) return valid(entity(h).vehicle) end)
    bind("PED::GET_VEHICLE_PED_IS_USING", function(h) return entity(h).vehicle or M.zero end)
    bind("PED::GET_PED_NEARBY_VEHICLES", function(h, out) nearby(M.vehicles, h, out, 0x100010000) end)
    bind("PED::GET_PED_NEARBY_PEDS", function(h, out) nearby(M.peds, h, out, 0x100020000) end)
    bind("VEHICLE::GET_DRIVER_OF_VEHICLE", function(h) return entity(h).driver or M.zero end)
    bind("VEHICLE::IS_VEHICLE_SIREN_ON", get("siren"))
    bind("VEHICLE::IS_VEHICLE_STOPPED", function(h) return entity(h).speed == 0 end)
    bind("ENTITY::DOES_ENTITY_EXIST", function(h) return M.entities[h] ~= nil and M.entities[h].exists == true end)
    bind("ENTITY::IS_ENTITY_A_PED", function(h) return entity(h).kind == "ped" end)
    bind("ENTITY::IS_ENTITY_A_VEHICLE", function(h) return entity(h).kind == "vehicle" end)
    bind("ENTITY::IS_ENTITY_DEAD", get("dead"))
    bind("ENTITY::GET_ENTITY_POPULATION_TYPE", get("pop"))
    bind("ENTITY::GET_ENTITY_SPEED", get("speed"))
    bind("ENTITY::GET_ENTITY_COORDS", function(h)
        local e = entity(h)
        return e.x, e.y, e.z
    end)
    bind("ENTITY::GET_ENTITY_FORWARD_VECTOR", function(h)
        local e = entity(h)
        return e.fx, e.fy, e.fz
    end)
    bind("ENTITY::GET_ENTITY_SPEED_VECTOR", function(h, relative)
        local e = entity(h)
        if relative then return 0, e.speed, 0 end
        return e.vx or e.fx * e.speed, e.vy or e.fy * e.speed, e.vz or e.fz * e.speed
    end)
    bind("ENTITY::GET_ENTITY_VELOCITY", handlers["ENTITY::GET_ENTITY_SPEED_VECTOR"])
    bind("ENTITY::HAS_ENTITY_COLLIDED_WITH_ANYTHING", function(h)
        return entity(h).collision or ((h == M.player or h == M.car) and M.collision)
    end)
    bind("PED::SET_DRIVER_ABILITY", set("ability"))
    bind("PED::SET_DRIVER_AGGRESSIVENESS", set("aggression"))
    bind("TASK::SET_DRIVE_TASK_DRIVING_STYLE", set("style"))
    bind("TASK::SET_DRIVE_TASK_CRUISE_SPEED", set("cruise"))
    bind("LAW::GET_WANTED_SCORE", state("wanted"))
    bind("LAW::ARE_WITNESSES_ACTIVE", state("activeWitness"))
    bind("LAW::IS_LAW_INCIDENT_ACTIVE", state("incident"))
    bind("LAW::_HAS_LAW_WANTED_INCIDENT_FOR_PED", state("incident"))
    bind("LAW::_SUPPRESS_WITNESS_REPORTS_FOR_PED", toggle("witness"))
    bind("LAW::_SUPPRESS_LAW_REACTIONS_TO_PED", toggle("reaction"))
    bind("LAW::_SUPPRESS_WITNESSES_FOR_PED", toggle("witnessesSuppressed"))
    bind("EVENT::SUPPRESS_AGITATION_EVENTS_NEXT_FRAME", function() M.agitation = true end)

    local function resolve(name)
        if M.missing[name] or not (handlers[name] or M.override[name]) then return nil end
        if not hashes[name] then
            local hash = string.format("0x%016X", #names + 1)
            table.insert(names, name)
            names[hash], hashes[name] = name, hash
        end
        return hashes[name]
    end

    local function invoke(target, sig, ...)
        local name = names[target] or target
        table.insert(M.calls, { name = name, sig = sig, args = {...}, at = M.now })
        if M.fail[name] then error("simulated failure: " .. name) end
        local fn = M.override[name] or handlers[name]
        if not fn then M.unknown[name] = true end
        assert(M.available and not M.missing[name] and fn, "unavailable native: " .. name)
        if name == "PLAYER::PLAYER_ID" and sig == "->u64" and not M.override[name] then
            return "0x0000000000000000"
        end
        return fn(...)
    end
    vise.native = {available = state("available"), resolve = resolve, call = invoke, handle_valid = valid}
    vise.story = {is_mission_active = function()
        if M.fail.story then return nil, "simulated mission state unavailable" end
        return M.mission
    end}
    vise.perf = {now_ms = state("now")}
    vise.input = {
        just_pressed = function(vk) return M.pressed[vk] == true end,
        is_down = function(vk) return M.down[vk] == true or M.pressed[vk] == true end
    }
    function vise.log(message) table.insert(M.logs, message) end
    function vise.on_tick(fn) table.insert(ticks, fn) end
    function vise.on_unload(fn) table.insert(unloads, fn) end
    function M.press(vk) M.pressed[vk] = true end
    function M.tick(dt, n)
        dt = dt or 1 / 60
        for _ = 1, n or 1 do
            M.now += dt * 1000
            M.agitation = false
            for _, fn in ipairs(ticks) do fn(dt) end
            table.clear(M.pressed)
        end
    end
    function M.unload(reason)
        for i = #unloads, 1, -1 do unloads[i](reason or "removed") end
        table.clear(unloads)
        table.clear(ticks)
    end
    function M.count(name, handle)
        local n = 0
        for _, c in ipairs(M.calls) do
            if c.name == name and (not handle or c.args[1] == handle) then n += 1 end
        end
        return n
    end
    function M.last(name, handle)
        for i = #M.calls, 1, -1 do
            local c = M.calls[i]
            if c.name == name and (not handle or c.args[1] == handle) then return c end
        end
        return nil
    end
    function M.clear() table.clear(M.calls) end
end
