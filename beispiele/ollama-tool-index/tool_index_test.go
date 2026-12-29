package openai

import (
	"encoding/json"
	"reflect"
	"testing"

	"github.com/ollama/ollama/api"
)

// Synthetic native responses, not a model or HTTP session.
func TestKnowledgeBaseToolIndex(t *testing.T) {
	type call struct {
		ID       string `json:"id"`
		Index    int    `json:"index"`
		Function struct {
			Name      string `json:"name"`
			Arguments string `json:"arguments"`
		} `json:"function"`
	}
	type observed struct {
		ID    string
		Index int
		Item  string
	}
	native := func(id string, index int, item string) api.ToolCall {
		args := api.NewToolCallFunctionArguments()
		args.Set("item", item)
		return api.ToolCall{ID: id, Function: api.ToolCallFunction{
			Index: index, Name: "inspect", Arguments: args,
		}}
	}
	response := func(calls ...api.ToolCall) api.ChatResponse {
		return api.ChatResponse{Message: api.Message{Role: "assistant", ToolCalls: calls}}
	}
	mixed := response(native("mixed", 0, "sensor"))
	mixed.Message.Thinking = "synthetic reasoning"
	cases := []struct {
		name       string
		responses  []api.ChatResponse
		chunkCount int
		want       []observed
	}{
		{"distinct_ids_same_index_separate", []api.ChatResponse{
			response(native("a", 0, "north")), response(native("b", 0, "south")),
		}, 2, []observed{{"a", 0, "north"}, {"b", 0, "south"}}},
		{"distinct_ids_same_index_together", []api.ChatResponse{
			response(native("a", 0, "north"), native("b", 0, "south")),
		}, 1, []observed{{"a", 0, "north"}, {"b", 0, "south"}}},
		{"distinct_indices", []api.ChatResponse{
			response(native("a", 0, "north"), native("b", 1, "south")),
		}, 1, []observed{{"a", 0, "north"}, {"b", 1, "south"}}},
		{"missing_id", []api.ChatResponse{
			response(native("", 0, "unknown")),
		}, 1, []observed{{"", 0, "unknown"}}},
		{"repeated_id_not_deduplicated", []api.ChatResponse{
			response(native("a", 0, "north")), response(native("a", 0, "north")),
		}, 2, []observed{{"a", 0, "north"}, {"a", 0, "north"}}},
		{"reasoning_and_call_split", []api.ChatResponse{mixed}, 2,
			[]observed{{"mixed", 0, "sensor"}}},
	}
	for _, tc := range cases {
		t.Run(tc.name, func(t *testing.T) {
			var got []observed
			count := 0
			for _, r := range tc.responses {
				for _, chunk := range ToStreamChunks("synthetic", r, count == 0) {
					count++
					wire, err := json.Marshal(chunk)
					if err != nil {
						t.Fatal(err)
					}
					var decoded struct {
						Choices []struct {
							Delta struct {
								Calls []call `json:"tool_calls"`
							} `json:"delta"`
						} `json:"choices"`
					}
					if err := json.Unmarshal(wire, &decoded); err != nil {
						t.Fatal(err)
					}
					for _, choice := range decoded.Choices {
						for _, c := range choice.Delta.Calls {
							var args map[string]string
							if err := json.Unmarshal([]byte(c.Function.Arguments), &args); err != nil {
								t.Fatal(err)
							}
							if c.Function.Name != "inspect" || len(args) != 1 {
								t.Fatalf("unexpected call: %#v", c)
							}
							got = append(got, observed{c.ID, c.Index, args["item"]})
						}
					}
				}
			}
			if count != tc.chunkCount || !reflect.DeepEqual(got, tc.want) {
				t.Fatalf("chunks=%d, calls=%#v; want %d, %#v", count, got, tc.chunkCount, tc.want)
			}
		})
	}
}
