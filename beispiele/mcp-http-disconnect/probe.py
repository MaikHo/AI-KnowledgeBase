import asyncio
import json
from mcp.server import Server
from mcp.server._streamable_http_modern import handle_modern_request
from mcp_types import CLIENT_INFO_META_KEY, CLIENT_CAPABILITIES_META_KEY, PROTOCOL_VERSION_META_KEY, ListToolsResult
from mcp_types.version import LATEST_MODERN_VERSION
from mcp.shared.inbound import MCP_PROTOCOL_VERSION_HEADER, MCP_METHOD_HEADER

async def scenario(json_response, cancel_json):
    entered, disconnect, release, cancellation = (asyncio.Event() for _ in range(4))
    effects, sent = [], []
    received = 0

    async def list_tools(ctx, params):
        effects.append("before")
        entered.set()
        try:
            await release.wait()
            effects.append("after")
            return ListToolsResult(tools=[], ttl_ms=0, cache_scope="public")
        except asyncio.CancelledError:
            cancellation.set()
            raise

    server = Server("test", on_list_tools=list_tools)
    body = json.dumps({"jsonrpc":"2.0","id":1,"method":"tools/list",
                       "params":{"_meta":{PROTOCOL_VERSION_META_KEY:LATEST_MODERN_VERSION,
                                           CLIENT_INFO_META_KEY:{"name":"synthetic","version":"0.0.0"},
                                           CLIENT_CAPABILITIES_META_KEY:{}}}}).encode()
    scope = {"type":"http","asgi":{"version":"3.0"},"http_version":"1.1","method":"POST",
        "scheme":"http","path":"/mcp","raw_path":b"/mcp","query_string":b"","root_path":"",
        "client":("127.0.0.1",10000),"server":("127.0.0.1",8000),
        "headers":[(MCP_PROTOCOL_VERSION_HEADER.encode().lower(),LATEST_MODERN_VERSION.encode()),
                   (MCP_METHOD_HEADER.encode().lower(),b"tools/list"),
                   (b"content-type",b"application/json"),(b"accept",b"application/json, text/event-stream")]}
    async def receive():
        nonlocal received
        received += 1
        if received == 1:
            return {"type":"http.request","body":body,"more_body":False}
        await disconnect.wait()
        return {"type":"http.disconnect"}
    async def send(message):
        sent.append(message["type"])

    async with server.lifespan(server) as state:
        task = asyncio.create_task(handle_modern_request(server,None,json_response,state,scope,receive,send,
                          json_cancel_on_disconnect=cancel_json))
        try:
            await asyncio.wait_for(entered.wait(),3)
            disconnect.set()
            if json_response and not cancel_json:
                # The JSON-only default does not register a disconnect watcher.
                assert received == 1
                release.set()
            else:
                await asyncio.wait_for(cancellation.wait(),3)
                assert received >= 2
            await asyncio.wait_for(task,3)
        finally:
            release.set()
            if not task.done():
                task.cancel()
                await asyncio.gather(task,return_exceptions=True)
    expected=["before","after"] if json_response and not cancel_json else ["before"]
    assert effects==expected,(json_response,cancel_json,effects,sent)
    assert cancellation.is_set()==(not json_response or cancel_json)
    print(f"json={json_response}, cancel_json={cancel_json}: effects={effects}, cancelled={cancellation.is_set()}, receive_calls={received}")

async def main():
    for args in [(False,False),(True,False),(True,True),(False,True)]:
        await scenario(*args)
asyncio.run(main())
