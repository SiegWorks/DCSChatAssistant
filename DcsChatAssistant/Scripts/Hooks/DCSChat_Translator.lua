-- File: DCSChat_Translator.lua
-- Version: 0.1.8
-- DCS Chat Translator Hook v0.1.8 (capture + send)
local TAG = "DCSChatAssistant"
local outputDir = nil
local sessionId = ""
local sessionCounter = 0
local sessionSeed = tostring({})
local lastStateAt = 0

local function logInfo(message)
    if log and log.write and log.INFO then
        pcall(log.write, TAG, log.INFO, tostring(message))
    end
end

local function logError(message)
    if log and log.write and log.ERROR then
        pcall(log.write, TAG, log.ERROR, tostring(message))
    end
end

local function jsonEscape(value)
    local s = tostring(value or "")
    return '"' .. s:gsub('[%z\1-\31\\"]', function(c)
        local map = {
            ['"'] = '\\"', ['\\'] = '\\\\', ['\b'] = '\\b',
            ['\f'] = '\\f', ['\n'] = '\\n', ['\r'] = '\\r', ['\t'] = '\\t'
        }
        return map[c] or string.format("\\u%04x", string.byte(c))
    end) .. '"'
end

local function ensureOutputDirectory()
    if outputDir then return true end

    if not lfs or not lfs.writedir or not lfs.mkdir then
        logError("LuaFileSystem (lfs) is unavailable.")
        return false
    end

    local writeDir = lfs.writedir()
    if not writeDir then
        logError("Could not determine Saved Games write directory.")
        return false
    end

    local logsDir = writeDir .. "Logs/"
    if not lfs.attributes(logsDir) then
        local ok = lfs.mkdir(logsDir)
        if not ok and not lfs.attributes(logsDir) then
            logError("Could not create Logs directory.")
            return false
        end
    end

    outputDir = logsDir .. "DCSChatAssistant/"
    if not lfs.attributes(outputDir) then
        local ok = lfs.mkdir(outputDir)
        if not ok and not lfs.attributes(outputDir) then
            logError("Could not create DCSChatAssistant directory.")
            outputDir = nil
            return false
        end
    end

    return true
end

local function getPlayerInfo(playerId)
    if playerId == nil or playerId == 0 then return "" end
    if net and type(net.get_player_info) == "function" then
        local ok, info = pcall(net.get_player_info, playerId)
        if ok and type(info) == "table" then
            return info.name or info.player_name or "", info.side
        end
    end
    return ""
end

local function writeChat(message, from, to, source)
    if message == nil then return end
    if not ensureOutputDirectory() then return end

    local name, side = getPlayerInfo(from)
    local line = "{"
        .. '"captured_at":' .. jsonEscape(os.date("%Y-%m-%dT%H:%M:%S"))
        .. ',"source":' .. jsonEscape(source or "onChatMessage")
        .. ',"session_id":' .. jsonEscape(sessionId)
        .. ',"from_player_id":' .. jsonEscape(from)
        .. ',"player_name":' .. jsonEscape(name)
        .. ',"to_player_id":' .. jsonEscape(to)
        .. ',"side":' .. (type(side) == "number" and tostring(side) or "null")
        .. ',"message":' .. jsonEscape(message)
        .. "}\n"

    local file, err = io.open(outputDir .. "DCSChatAssistant_Chat_" .. os.date("%Y%m%d") .. ".jsonl", "ab")
    if not file then
        logError("Could not open log file: " .. tostring(err))
        return
    end
    local ok, writeErr = file:write(line)
    local closed, closeErr = file:close()
    if ok == false or (ok == nil and writeErr ~= nil) or closed == false or (closed == nil and closeErr ~= nil) then
        logError("Failed to write chat record: write=" .. tostring(writeErr) .. "; close=" .. tostring(closeErr))
    end
end

local callbacks = {}
local lastPoll = 0
local connected = false
local localPlayerName = ""

local function publishContextState()
    if not ensureOutputDirectory() then return end
    if connected and net and type(net.get_my_player_id) == "function" then
        local ok, id = pcall(net.get_my_player_id)
        if ok then
            local name = getPlayerInfo(id)
            if name ~= "" then localPlayerName = name end
        end
    end
    local line = '{"session_id":' .. jsonEscape(sessionId)
        .. ',"player_name":' .. jsonEscape(localPlayerName)
        .. ',"connected":' .. tostring(connected)
        .. ',"updated_at":' .. tostring(os.time()) .. '}'
    local file = io.open(outputDir .. "context_state.json", "wb")
    if file then file:write(line); file:close() end
end


local function pollSend()
    if not ensureOutputDirectory() then return end
    local dir = outputDir .. "send/"
    if not lfs.attributes(dir) then return end
    for name in lfs.dir(dir) do
        local id = name:match("^([a-f0-9]+)%.req$")
        if id and #id == 32 then
            local path = dir .. name
            local file = io.open(path, "rb")
            if file then
                local raw = file:read("*a")
                file:close()
                -- Claim by deleting before calling API; never retry a claimed request.
                if os.remove(path) then
                    local ok, result = pcall(function()
                        local req = net.json2lua(raw)
                        if type(req) ~= "table" or req.id ~= id or type(req.expires) ~= "number" or req.expires < os.time() then return "Expired or invalid request" end
                        if type(req.all) ~= "boolean" or type(req.message) ~= "string" or req.message == "" or req.message:find("[%z\r\n]") then return "Invalid message" end
                        if not connected or not DCS.isMultiplayer() then return "Not connected to multiplayer" end
                        local myId = net.get_my_player_id()
                        if type(myId) ~= "number" or myId <= 0 then return "Local player ID unavailable" end
                        local name, side = getPlayerInfo(myId)
                        local sent = net.send_chat(req.message, req.all)
                        if sent == false then return "DCS rejected chat" end
                        return "OK\n{\"from_player_id\":" .. jsonEscape(myId) .. ",\"player_name\":" .. jsonEscape(name) .. ",\"side\":" .. (type(side) == "number" and tostring(side) or "null") .. "}"
                    end)
                    if not ok then result = tostring(result) end
                    local ack = dir .. id .. ".ack"
                    local f = io.open(ack .. ".tmp", "wb")
                    if f then f:write(result); f:close(); os.rename(ack .. ".tmp", ack) end
                    logInfo("Send request " .. id .. ": " .. tostring(result))
                end
            end
            break
        end
    end
end

function callbacks.onSimulationFrame()
    local now = DCS.getRealTime()
    if now - lastPoll < 0.25 and now >= lastPoll then return end
    lastPoll = now
    local wall = os.time()
    if connected and wall ~= lastStateAt then
        lastStateAt = wall
        local stateOk, stateErr = pcall(publishContextState)
        if not stateOk then logError("Context state: " .. tostring(stateErr)) end
    end
    local ok, err = pcall(pollSend)
    if not ok then logError("Send poll: " .. tostring(err)) end
end

function callbacks.onChatMessage(message, from, to)
    logInfo("onChatMessage fired; from=" .. tostring(from)
        .. "; message=" .. tostring(message))
    writeChat(message, from, to)
end

function callbacks.onNetConnect()
    connected = true
    localPlayerName = ""
    sessionCounter = sessionCounter + 1
    sessionId = tostring(os.time()) .. ":" .. sessionSeed .. ":" .. tostring(sessionCounter)
    lastStateAt = 0
    local ok, err = pcall(function()
        writeChat("", 0, 0, "contextSession")
        publishContextState()
    end)
    if not ok then logError("Context connect: " .. tostring(err)) end
    logInfo("Multiplayer connection established.")
end

function callbacks.onNetDisconnect()
    connected = false
    -- Retain the session and local name until the next connection.
    local ok, err = pcall(publishContextState)
    if not ok then logError("Context disconnect: " .. tostring(err)) end
    logInfo("Multiplayer connection closed.")
end

if DCS and type(DCS.setUserCallbacks) == "function" then
    DCS.setUserCallbacks(callbacks)
    logInfo("v0.1.8 loaded. Waiting for onChatMessage callback.")
else
    logError("DCS.setUserCallbacks() is unavailable; callback not registered.")
end
