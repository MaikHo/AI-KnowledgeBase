// Run inside the openai package of one of the pinned Ollama source trees (see README).
package openai_test

import (
	"encoding/json"
	"fmt"
	"os"
	"testing"

	"github.com/ollama/ollama/openai"
)

func TestKnowledgeBaseHistoryReplay(t *testing.T) {
	version := os.Getenv("KB_OLLAMA_VERSION")
	if version != "0.40.25" && version != "0.40.26" {
		t.Fatal("set KB_OLLAMA_VERSION to the exact checked-out version")
	}
	fixed := version == "0.40.26"
	tests := []struct {
		name, function, toolName, wanted string
		accepted                         bool
	}{
		{"blank", `,"function":{"name":"list_items","arguments":""}`, "list_items", `{}`, fixed},
		{"whitespace", `,"function":{"name":"list_items","arguments":" \t\n"}`, "list_items", `{}`, fixed},
		{"object", `,"function":{"name":"list_items","arguments":"{\"limit\":2}"}`, "list_items", `{"limit":2}`, true},
		{"empty_object", `,"function":{"name":"list_items","arguments":"{}"}`, "list_items", `{}`, true},
		{"missing_arguments", `,"function":{"name":"list_items"}`, "list_items", ``, false},
		{"null_arguments", `,"function":{"name":"list_items","arguments":null}`, "list_items", ``, false},
		{"null_function", `,"function":null`, "", ``, false},
		{"missing_function", ``, "", ``, false},
		{"malformed_arguments", `,"function":{"name":"list_items","arguments":"{"}`, "list_items", ``, false},
		// A replayed mutation with a required property is deliberately incomplete.
		// Accepted conversion is not evidence that that operation was valid or executed.
		{"required_blank", `,"function":{"name":"set_status","arguments":""}`, "set_status", `{}`, fixed},
		{"required_empty_object", `,"function":{"name":"set_status","arguments":"{}"}`, "set_status", `{}`, true},
		{"required_valid_object", `,"function":{"name":"set_status","arguments":"{\"status\":\"ready\"}"}`, "set_status", `{"status":"ready"}`, true},
	}
	for _, tc := range tests {
		t.Run(tc.name, func(t *testing.T) {
			wire := fmt.Sprintf(`{"model":"synthetic-only","messages":[
                {"role":"user","content":"Read history"},
                {"role":"assistant","content":null,"tool_calls":[{"id":"history_1","type":"function"%s}]},
                {"role":"tool","tool_call_id":"history_1","content":"synthetic prior result"}
            ],"tools":[{"type":"function","function":{"name":"list_items","parameters":{"type":"object"}}},
                {"type":"function","function":{"name":"set_status","parameters":{"type":"object","properties":{"status":{"type":"string"}},"required":["status"]}}}]}`, tc.function)
			var request openai.ChatCompletionRequest
			if err := json.Unmarshal([]byte(wire), &request); err != nil {
				t.Fatalf("wire decode: %v", err)
			}
			converted, err := openai.FromChatRequest(request)
			if !tc.accepted {
				if err == nil || err.Error() != "invalid tool call arguments" {
					t.Fatalf("expected converter rejection, got %v", err)
				}
				t.Log("rejected by converter")
				return
			}
			if err != nil || len(converted.Messages) != 3 || len(converted.Messages[1].ToolCalls) != 1 {
				t.Fatalf("expected converted history, got %v", err)
			}
			call := converted.Messages[1].ToolCalls[0]
			result := converted.Messages[2]
			if call.ID != "history_1" || call.Function.Name != tc.toolName || call.Function.Arguments.String() != tc.wanted {
				t.Fatalf("unexpected call id/name/arguments: %+v", call)
			}
			if result.ToolCallID != call.ID || result.ToolName != call.Function.Name {
				t.Fatalf("result does not match call: %+v", result)
			}
			t.Logf("accepted history: %s %s, matching result; required field present=%t", call.Function.Name,
				call.Function.Arguments.String(), call.Function.Arguments.ToMap()["status"] != nil)
		})
	}
}
