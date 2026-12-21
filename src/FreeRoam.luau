--!nonstrict
-- SPDX-License-Identifier: GPL-3.0-or-later
-- Single-player free roam, build 1.0.2.1. The launcher writes these two
-- switches when it starts the optional script host. No menu or hotkeys.
local TRAFFIC_ENABLED = false
local POLICE_ENABLED = false
if not TRAFFIC_ENABLED and not POLICE_ENABLED then return end
local SCAN_INTERVAL = 0.20
local DRIVING_STYLE = 786603
local GRACE_SECONDS = 2.5
local COOLDOWN = 8
local clock, nextScan, nextReport, nextError = 0, 0, 0, 0
local activePed, lastBody, heldPed
local releaseAt, blockedUntil, coolUntil = 0, 0, 0
local hadContact, hadWitness = false, false
local tuned, slowing = {}, {}
local stats = { scans = 0, drivers = 0, eased = 0, grace = 0, errors = 0, arrays = 0 }
local call = vise.native.call

local function log(s)
    vise.log("[Seaglass] " .. s)
end

local function exists(h)
    return vise.native.handle_valid(h) and call("ENTITY::DOES_ENTITY_EXIST", "h->b", h) == true
end

local function livePed(h)
    return exists(h) and call("ENTITY::IS_ENTITY_A_PED", "h->b", h) == true
        and call("ENTITY::IS_ENTITY_DEAD", "h->b", h) == false
end

local function liveCar(h)
    return exists(h) and call("ENTITY::IS_ENTITY_A_VEHICLE", "h->b", h) == true
        and call("ENTITY::IS_ENTITY_DEAD", "h->b", h) == false
end

-- The two toggles are scoped to the current protagonist. A failed reset stays
-- pending so a transient host error cannot strand a flag until the next event.
local function release()
    if not heldPed then return true end
    if not exists(heldPed) then heldPed = nil return true end
    local ok1 = pcall(call, "LAW::_SUPPRESS_WITNESS_REPORTS_FOR_PED", "h,b->", heldPed, false)
    local ok2 = pcall(call, "LAW::_SUPPRESS_LAW_REACTIONS_TO_PED", "h,b->", heldPed, false)
    if ok1 and ok2 then heldPed = nil return true end
    return false
end

local function cancelGrace(delay)
    blockedUntil = math.max(blockedUntil, clock + delay)
    releaseAt = 0
    release()
end

local function grace(ped, body, inCar, speed)
    if lastBody ~= body then
        if lastBody then cancelGrace(0.5) end
        lastBody = body
        hadContact, hadWitness = false, false
    end
    if heldPed and clock >= releaseAt and not release() then return end
    if not (speed >= 0 and speed <= (if inCar then 13 else 8)) then
        cancelGrace(2.5)
        return
    end
    if call("PED::IS_PED_SHOOTING", "h->b", ped) ~= false
        or call("PED::IS_PED_IN_MELEE_COMBAT", "h->b", ped) ~= false
        or call("PED::IS_PED_JACKING", "h->b", ped) ~= false
        or call("WEAPON::IS_PED_ARMED", "h,i32->b", ped, 7) ~= false
        or call("PLAYER::IS_PLAYER_FREE_AIMING", "i32->b", 0) ~= false then
        cancelGrace(6)
        return
    end
    local contact = call("ENTITY::HAS_ENTITY_COLLIDED_WITH_ANYTHING", "h->b", body)
    local witness = call("LAW::ARE_WITNESSES_ACTIVE", "h->b", ped)
    if type(contact) ~= "boolean" or type(witness) ~= "boolean" then
        cancelGrace(2.5)
        return
    end
    local trigger = (contact and not hadContact) or (witness and not hadWitness)
    hadContact, hadWitness = contact, witness
    if clock < blockedUntil then return end
    if trigger and not heldPed and clock >= coolUntil then
        heldPed, releaseAt, coolUntil = ped, clock + GRACE_SECONDS, clock + COOLDOWN
        call("LAW::_SUPPRESS_LAW_REACTIONS_TO_PED", "h,b->", ped, true)
        call("LAW::_SUPPRESS_WITNESS_REPORTS_FOR_PED", "h,b->", ped, true)
        stats.grace += 1
    end
    -- Defuse routine jostling before it becomes a report. This native lasts
    -- one frame. In a car apply it only during an actual grace window.
    if heldPed or (not inCar and clock >= coolUntil) then
        call("EVENT::SUPPRESS_AGITATION_EVENTS_NEXT_FRAME", "->")
    end
end

-- GET_PED_NEARBY_VEHICLES returns a managed array reference. Copy only the
-- bounded handle block this tick. Never retain the reference or write memory.
local function vehicles(ped)
    local out = buffer.create(64)
    call("PED::GET_PED_NEARBY_VEHICLES", "h,buf->", ped, out)
    local base = buffer.readu32(out, 0) + buffer.readu32(out, 4) * 4294967296
    if base < 65536 or base >= 140737488351232 or base % 8 ~= 0 then return nil end
    local header = vise.memory.read(base, 40)
    if not header or buffer.len(header) ~= 40 or buffer.readu32(header, 20) ~= 0 then return nil end
    local count = buffer.readu32(header, 16)
    if count > 512 then return nil end
    count = math.min(count, 48)
    if count == 0 then return buffer.create(0) end
    local rows = vise.memory.read(base + 40, count * 16)
    if rows and buffer.len(rows) == count * 16 then return rows end
    return nil
end

local function population(h)
    return call("ENTITY::GET_ENTITY_POPULATION_TYPE", "h->i32", h)
end

local function ambient(h)
    local pop = population(h)
    return pop == 1 or pop == 5 or pop == 6
end

local function civilian(car, driver, player)
    if driver == player or not livePed(driver) then return false end
    local origin = population(car)
    local kind = population(driver)
    -- On this build an ordinary occupied car can also report 6/6. Require
    -- movement before applying any changes to that group, never parked pairs.
    if origin == 6 or kind == 6 then
        if origin ~= 6 or kind ~= 6 then return false end
        if not slowing[driver] and call("ENTITY::GET_ENTITY_SPEED", "h->f32", car) < 1 then return false end
    elseif kind ~= 1 and kind ~= 5 then
        return false
    end
    return call("PED::IS_PED_A_PLAYER", "h->b", driver) == false
        and call("PED::_IS_PED_A_COP", "h->b", driver) == false
        and call("VEHICLE::IS_VEHICLE_SIREN_ON", "h->b", car) == false
        and call("PED::IS_PED_FLEEING", "h->b", driver) == false
        and call("PED::IS_PED_IN_COMBAT", "h,h->b", driver, player) == false
end

-- There is no getter for the original cruise target. Return a closing driver
-- to their observed approach speed, only while the same civilian is driving.
local function restore(driver, s, player)
    if liveCar(s.car) and ambient(s.car)
        and call("VEHICLE::GET_DRIVER_OF_VEHICLE", "h->h", s.car) == driver
        and civilian(s.car, driver, player) then
        call("TASK::SET_DRIVE_TASK_CRUISE_SPEED", "h,f32->", driver, s.speed)
    end
end

local function expire(player, all)
    for driver, s in pairs(slowing) do
        if all or clock >= s.untilTime then
            if player and exists(player) then restore(driver, s, player) end
            slowing[driver] = nil
        end
    end
    for driver, s in pairs(tuned) do
        if all or clock >= s.nextTime + 3 then tuned[driver] = nil end
    end
end

local function scan(ped, car, speed)
    local rows = vehicles(ped)
    stats.scans += 1
    if not rows then return end
    stats.arrays += 1
    local x, y, z = call("ENTITY::GET_ENTITY_COORDS", "h,b->v3", car, true)
    local fx, fy = call("ENTITY::GET_ENTITY_FORWARD_VECTOR", "h->v3", car)
    local vx, vy = call("ENTITY::GET_ENTITY_SPEED_VECTOR", "h,b->v3", car, false)
    if fx*fx + fy*fy < 0.8 or vx*fx + vy*fy < -1 then return end
    local candidates = {}
    for i = 0, buffer.len(rows) - 16, 16 do
        local other = buffer.readstring(rows, i, 16)
        if other == car or not liveCar(other) or not ambient(other) then continue end
        local ox, oy, oz = call("ENTITY::GET_ENTITY_COORDS", "h,b->v3", other, true)
        local dx, dy = ox - x, oy - y
        local along, across = dx*fx + dy*fy, math.abs(dx*fy - dy*fx)
        if math.abs(oz - z) > 2.5 or across > 5.8 or along < -42 or along > 32 then continue end
        local hx, hy = call("ENTITY::GET_ENTITY_FORWARD_VECTOR", "h->v3", other)
        local dot = hx*fx + hy*fy
        if dot < 0.7 then continue end
        table.insert(candidates, {car = other, along = along, across = across, dot = dot, d2 = dx*dx + dy*dy})
    end
    table.sort(candidates, function(a,b) return a.d2 < b.d2 end)
    for i = 1, math.min(18, #candidates) do
        local c = candidates[i]
        local d = call("VEHICLE::GET_DRIVER_OF_VEHICLE", "h->h", c.car)
        if not civilian(c.car, d, ped) then continue end
        local old = tuned[d]
        if not old or old.car ~= c.car or clock >= old.nextTime then
            call("PED::SET_DRIVER_ABILITY", "h,f32->", d, 1)
            call("PED::SET_DRIVER_AGGRESSIVENESS", "h,f32->", d, 0)
            call("TASK::SET_DRIVE_TASK_DRIVING_STYLE", "h,i32->", d, DRIVING_STYLE)
            tuned[d] = {car = c.car, nextTime = clock + 3, retry = old and old.retry or 0}
            stats.drivers += 1
        end
        -- Only ease the cruise request of a rapidly closing, aligned follower.
        -- Never force velocity, brake, steer or replace a route.
        if c.along > -4 or c.across > 1.65 or c.dot < 0.94 or slowing[d]
            or clock < tuned[d].retry then continue end
        local ax, ay = call("ENTITY::GET_ENTITY_SPEED_VECTOR", "h,b->v3", c.car, false)
        local closing = (ax-vx)*fx + (ay-vy)*fy
        local gap = math.max(0, -c.along - 5)
        if closing <= 2 or gap > closing * 2.2 then continue end
        local before = call("ENTITY::GET_ENTITY_SPEED", "h->f32", c.car)
        local target = math.max(7, speed - 1.5)
        if before > target + 1 and before < 60 then
            slowing[d] = {car = c.car, speed = before, untilTime = clock + 1.25}
            tuned[d].retry = clock + 3
            call("TASK::SET_DRIVE_TASK_CRUISE_SPEED", "h,f32->", d, target)
            stats.eased += 1
        end
    end
end

local function pause()
    if POLICE_ENABLED then cancelGrace(3) end
    if TRAFFIC_ENABLED then expire(activePed, true) end
    activePed, lastBody = nil, nil
    hadContact, hadWitness = false, false
end

local function report(state)
    if clock < nextReport then return end
    nextReport = clock + 15
    log(string.format("%s | traffic reads %d/%d, driver updates %d, followers eased %d, grace windows %d, errors %d",
        state, stats.arrays, stats.scans, stats.drivers, stats.eased, stats.grace, stats.errors))
end

local function update()
    if not vise.native.available() then return end
    if vise.story.is_mission_active() ~= false then
        pause()
        report("story busy or unknown")
        return
    end
    local ped = call("PLAYER::PLAYER_PED_ID", "->h")
    if activePed and ped ~= activePed then pause() end
    if not livePed(ped) or call("PLAYER::GET_PLAYER_WANTED_LEVEL", "h->i32", ped) ~= 0
        or call("LAW::GET_WANTED_SCORE", "h->i32", ped) ~= 0
        or call("PED::IS_PED_GETTING_INTO_A_VEHICLE", "h->b", ped) ~= false then
        pause()
        report("player unavailable, wanted or entering")
        return
    end
    local inCar = call("PED::IS_PED_IN_ANY_VEHICLE", "h,b,b,b->b", ped, false, false, false)
    local body = ped
    if inCar then
        body = call("PED::GET_VEHICLE_PED_IS_USING", "h,b->h", ped, false)
        if not liveCar(body) or call("VEHICLE::GET_DRIVER_OF_VEHICLE", "h->h", body) ~= ped then
            pause()
            report("passenger")
            return
        end
    elseif inCar ~= false then
        pause()
        return
    end
    if not inCar and not POLICE_ENABLED then
        expire(ped, true)
        return
    end
    local speed = call("ENTITY::GET_ENTITY_SPEED", "h->f32", body)
    if not activePed then
        activePed = ped
        nextReport = 0
    end
    if POLICE_ENABLED then grace(ped, body, inCar, speed) end
    if TRAFFIC_ENABLED then expire(ped, not inCar) end
    if TRAFFIC_ENABLED and inCar and clock >= nextScan then
        nextScan = clock + SCAN_INTERVAL
        scan(ped, body, speed)
    end
    report(if inCar then "driving" else "on foot")
end

local retryAt = 0
vise.on_tick(function(dt)
    clock += math.max(0, dt)
    if clock < retryAt then
        if heldPed and vise.native.available() then pcall(release) end
        return
    end
    local ok, err = pcall(update)
    if not ok then
        stats.errors += 1
        pcall(pause)
        retryAt = clock + 1
        if clock >= nextError then
            log("paused after host error " .. tostring(err))
            nextError = clock + 15
        end
    end
end)

vise.on_unload(function(reason)
    if reason ~= "shutdown" and vise.native.available() then pcall(pause) end
end)
log("Free roam | Traffic " .. tostring(TRAFFIC_ENABLED) .. " | Police " .. tostring(POLICE_ENABLED))
