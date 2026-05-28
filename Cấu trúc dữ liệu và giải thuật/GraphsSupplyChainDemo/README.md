# Graphs & Supply Chain Optimization (C# Demo)

Demo này mô phỏng một mạng lưới chuỗi cung ứng dưới dạng **directed graph**:

- Node: Supplier, Port, Warehouse, Retail, Sink
- Edge: tuyến vận chuyển có `capacity` và `unit cost`

## Mục tiêu tối ưu

Cho demand tại các điểm bán, tìm cách phân phối từ Supplier sao cho:

1. Tổng lượng giao là lớn nhất (đến mức demand yêu cầu)
2. Tổng chi phí vận chuyển là nhỏ nhất

Demo sử dụng thuật toán **Min-Cost Max-Flow** (successive shortest path với reduced cost/potential).

## Chạy demo

```bash
dotnet run --project ./GraphsSupplyChainDemo.csproj
```

## Kết quả in ra

- Tổng demand
- Tổng lượng đã giao
- Tổng chi phí tối ưu
- Luồng tối ưu trên từng cạnh (flow, unit cost, edge cost)
- Chi phí trung bình trên mỗi đơn vị hàng

## Gợi ý mở rộng

- Thêm thời gian vận chuyển và ràng buộc SLA
- Tối ưu đa mục tiêu: chi phí + thời gian + phát thải CO2
- Đọc dữ liệu từ CSV/JSON thay vì hard-code
